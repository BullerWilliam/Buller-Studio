using System.Text;
using WattleScript.Interpreter;
using WattleScript.Interpreter.Debugging;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private readonly List<(DynValue Function, string Name)> localDebugBuiltins = new();

    private void RegisterLocalDebugBuiltin(string name, DynValue function)
    {
        if (function.Type == DataType.Function) localDebugBuiltins.Add((function, name));
    }

    private static ScriptRuntimeException LocalDebugError(string text) => new($"debug: {text}");

    private static int LocalDebugLevel(DynValue value)
    {
        var number = Math.Truncate(value.CastToNumber() ?? double.NaN);
        if (!double.IsFinite(number) || number < 0 || number > int.MaxValue)
            throw LocalDebugError("expected a non-negative stack level.");
        return (int)number;
    }

    private static string LocalDebugString(DynValue value)
    {
        if (value.Type is DataType.String or DataType.Number && value.CastToString() is { } text)
        {
            int terminator = text.IndexOf('\0');
            return terminator < 0 ? text : text[..terminator];
        }
        throw LocalDebugError("expected a string.");
    }

    private static string LocalDebugName(string? name)
    {
        if (string.IsNullOrEmpty(name) || name.StartsWith('<') && name.EndsWith('>')) return "";
        foreach (var suffix in new[] { " (local)", " (global)" })
            if (name.EndsWith(suffix, StringComparison.Ordinal)) return name[..^suffix.Length];
        return name;
    }

    private static (string source, int line)? LocalDebugLocation(Script owner, SourceRef? location)
    {
        if (location is null) return null;
        if (location.IsClrLocation) return ("[C]", -1);
        if (location.SourceIdx < 0 || location.SourceIdx >= owner.SourceCodeCount) return null;
        return (owner.GetSourceCode(location.SourceIdx).Name, location.FromLine);
    }

    private static WatchItem[] LocalDebugStack(Coroutine target, Coroutine current, SourceRef? calling, int level)
    {
        if (target.State is CoroutineState.Dead or CoroutineState.NotStarted) return [];
        return target.GetStackTrace(level, ReferenceEquals(target, current) ? calling : null);
    }

    private void InstallLuauDebug()
    {
        localDebugBuiltins.Clear();
        var library = new Table(script);
        DynValue infoCallback = DynValue.Nil;
        infoCallback = DynValue.NewCallback((context, args) =>
        {
            if (args.Count < 2) throw LocalDebugError("expected a function or level, and options.");
            var current = context.GetCallingCoroutine();
            var target = args[0].Type == DataType.Thread ? args[0].Coroutine : current;
            int index = args[0].Type == DataType.Thread ? 1 : 0;
            if (args.Count <= index + 1) throw LocalDebugError("expected a level and options.");
            var value = args[index];
            string options = LocalDebugString(args[index + 1]);
            bool native = false;
            DynValue functionIdentity = DynValue.Nil;
            string name;
            (string source, int line)? location;
            bool explicitFunction = index == 0 && value.Type is (DataType.Function or DataType.ClrFunction);
            if (explicitFunction)
            {
                functionIdentity = value;
                native = value.Type == DataType.ClrFunction;
                var builtinName = value.Type == DataType.Function
                    ? localDebugBuiltins.FirstOrDefault(entry => ReferenceEquals(entry.Function.Function, value.Function)).Name
                    : null;
                if (builtinName is not null)
                {
                    native = true;
                    name = builtinName;
                    location = ("[C]", -1);
                }
                else if (value.Type == DataType.Function)
                {
                    if (options.Contains('l')) throw LocalDebugError("function declaration lines are unavailable in the local runtime.");
                    name = LocalDebugName(value.Function.Function.Name);
                    var definition = value.Function.Function.SourceRefs.FirstOrDefault(source => source is not null && !source.IsClrLocation);
                    location = LocalDebugLocation(value.Function.OwnerScript, definition);
                }
                else
                {
                    name = LocalDebugName(value.Callback.Name);
                    location = ("[C]", -1);
                }
            }
            else
            {
                int level = LocalDebugLevel(value);
                var frames = LocalDebugStack(target, current, context.CallingLocation, level);
                if (frames.Length == 0) return DynValue.Void;
                var frame = frames[0];
                if (ReferenceEquals(target, current) && level == 0)
                {
                    name = "info";
                    location = ("[C]", -1);
                    functionIdentity = infoCallback;
                    native = true;
                }
                else
                {
                    name = LocalDebugName(frame.Name);
                    location = LocalDebugLocation(target.OwnerScript, frame.Location);
                }
            }
            if (options.Distinct().Count() != options.Length || options.Any(c => c is not ('s' or 'l' or 'n' or 'f' or 'a')))
                throw LocalDebugError("invalid or duplicate info option.");
            if (options.Contains('a') && !native) throw LocalDebugError("argument arity is unavailable in the local runtime.");
            if (options.Contains('f') && functionIdentity.IsNil()) throw LocalDebugError("stack-frame function identity is unavailable in the local runtime.");

            var results = new List<DynValue>();
            foreach (var option in options)
            {
                switch (option)
                {
                    case 'n': results.Add(DynValue.NewString(name)); break;
                    case 's':
                    case 'l':
                        if (location is not { } found) throw LocalDebugError("source location is unavailable for this frame.");
                        results.Add(option == 's' ? DynValue.NewString(found.source) : DynValue.NewNumber(found.line));
                        break;
                    case 'f': results.Add(functionIdentity); break;
                    case 'a': results.Add(DynValue.NewNumber(0)); results.Add(DynValue.NewBoolean(true)); break;
                }
            }
            return results.Count == 0 ? DynValue.Void : results.Count == 1 ? results[0] : DynValue.NewTuple(results.ToArray());
        }, "info");
        library.Set("info", infoCallback);
        library.Set("traceback", DynValue.NewCallback((context, args) =>
        {
            var current = context.GetCallingCoroutine();
            var target = args.Count > 0 && args[0].Type == DataType.Thread ? args[0].Coroutine : current;
            int index = args.Count > 0 && args[0].Type == DataType.Thread ? 1 : 0;
            string? message = args.Count <= index || args[index].IsNil() ? null : LocalDebugString(args[index]);
            int level = args.Count <= index + 1 || args[index + 1].IsNil()
                ? (ReferenceEquals(target, current) ? 1 : 0) : LocalDebugLevel(args[index + 1]);
            var trace = new StringBuilder();
            if (message is not null) trace.Append(message).Append('\n');
            trace.Append("stack traceback:");
            var frames = LocalDebugStack(target, current, context.CallingLocation, level);
            for (int i = 0; i < frames.Length; i++)
            {
                var frame = frames[i];
                bool native = i == 0 && level == 0 && ReferenceEquals(target, current);
                var location = native ? ("[C]", -1) : LocalDebugLocation(target.OwnerScript, frame.Location);
                var name = native ? "traceback" : LocalDebugName(frame.Name);
                trace.Append("\n\t");
                if (location is { } found)
                {
                    trace.Append(found.Item1);
                    if (found.Item2 >= 0) trace.Append(':').Append(found.Item2);
                }
                else trace.Append("[source unavailable]");
                if (name.Length != 0) trace.Append(": in function '").Append(name).Append("'");
            }
            return DynValue.NewString(trace);
        }, "traceback"));
        script.Globals.Set("debug", DynValue.NewTable(library));
    }
}

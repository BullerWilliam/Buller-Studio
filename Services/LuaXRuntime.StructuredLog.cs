using System.Globalization;
using System.Text;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private sealed record LocalLogEntry(string Message, string MessageType, double Timestamp,
        Dictionary<string, object>? Context, string? LoggerPath);
    private sealed class LogSnapshotBudget
    {
        public int Entries = 256;
        public int Characters = 32768;
    }

    private const int LogMaxMessageLength = 16384;
    private const int LogMaxValueLength = 4096;
    private const int LogMaxKeyLength = 1024;
    private const int LogMaxDepth = 8;

    private DynValue StructuredLog(Table service, CallbackArguments args, string severity, LocalNamedLogger? logger = null, bool explicitSeverity = false)
    {
        var index = GetServiceMethodArgumentIndex(service, args);
        if (logger is not null && !IsLiveNamedLogger(logger))
            throw new ScriptRuntimeException("The logger is no longer live.");
        if (explicitSeverity)
        {
            if (args.Count <= index || args[index].Type != DataType.String
                || args[index].String is not ("MessageOutput" or "MessageInfo" or "MessageWarning" or "MessageError"))
                throw new ScriptRuntimeException("Logger:Log expects a MessageType.");
            severity = args[index++].String;
        }
        if (args.Count < index + 1 || args.Count > index + 2 || args[index].Type != DataType.String)
            throw new ScriptRuntimeException("Structured logging expects a message string and optional context dictionary.");
        Dictionary<string, object>? context = null;
        if (args.Count == index + 2 && !args[index + 1].IsNil())
        {
            var value = args[index + 1];
            if (value.Type != DataType.Table || runtimeTypeTags.TryGetValue(value.Table, out _))
                throw new ScriptRuntimeException("Structured logging context must be a dictionary.");
            context = SnapshotLogTable(value.Table, new HashSet<Table>(ReferenceEqualityComparer.Instance), 0, new LogSnapshotBudget());
        }
        var message = LimitLogText(args[index].String, LogMaxMessageLength);
        RecordScriptLog(context is null ? message : RenderLogTemplate(message, context), severity, context, logger);
        return DynValue.Nil;
    }

    private Dictionary<string, object> SnapshotLogTable(Table table, HashSet<Table> ancestors, int depth, LogSnapshotBudget budget)
    {
        var snapshot = new Dictionary<string, object>(StringComparer.Ordinal);
        ancestors.Add(table);
        try
        {
            foreach (var pair in table.Pairs)
            {
                if (budget.Entries <= 0 || budget.Characters <= 0) break;
                budget.Entries--;
                var key = pair.Key.Type switch
                {
                    DataType.String => pair.Key.String,
                    DataType.Number => pair.Key.Number.ToString("R", CultureInfo.InvariantCulture),
                    _ => null
                };
                if (key is null || key.Length > LogMaxKeyLength || key.Length > budget.Characters || pair.Value.IsNil()) continue;
                if (pair.Key.Type == DataType.Number && !table.Get(key).IsNil()) continue;
                budget.Characters -= key.Length;
                snapshot[key] = SnapshotLogValue(pair.Value, ancestors, depth + 1, budget);
            }
        }
        finally { ancestors.Remove(table); }
        return snapshot;
    }

    private object SnapshotLogValue(DynValue value, HashSet<Table> ancestors, int depth, LogSnapshotBudget budget)
    {
        if (value.Type == DataType.Boolean) return value.Boolean;
        if (value.Type == DataType.Number) return value.Number;
        if (value.Type == DataType.String) return CopyLogText(value.String, budget);
        if (value.Type is DataType.Function or DataType.ClrFunction) return CopyLogText("<function>", budget);
        if (value.Type == DataType.Table)
        {
            if (runtimeTypeTags.TryGetValue(value.Table, out var tag))
            {
                if (ReadLiveInstance(value) is { } instance)
                    return CopyLogText(InstanceAncestry.FullName(instance, FindParentNode,
                        item => ReadPendingAnimationString(item, "Name", item.Name)), budget);
                if (tag.Name == "Vector2" && TryReadVector2(value, out var vector2))
                    return CopyLogText(string.Join(", ", vector2.Select(x => x.ToString("R", CultureInfo.InvariantCulture))), budget);
                if (tag.Name == "Vector3" && TryReadVector3(value, out var vector3))
                    return CopyLogText(string.Join(", ", VectorArray(vector3).Select(x => x.ToString("R", CultureInfo.InvariantCulture))), budget);
                if (tag.Name == "EnumItem" && value.Table.Get("Name").Type == DataType.String)
                    return CopyLogText(value.Table.Get("Name").String, budget);
                return CopyLogText(value.ToPrintString(), budget);
            }
            if (ancestors.Contains(value.Table)) return CopyLogText("<cycle>", budget);
            if (depth >= LogMaxDepth) return CopyLogText("<truncated>", budget);
            return SnapshotLogTable(value.Table, ancestors, depth, budget);
        }
        return CopyLogText(value.ToPrintString(), budget);
    }

    private static string CopyLogText(string text, LogSnapshotBudget budget)
    {
        var result = LimitLogText(text, Math.Min(LogMaxValueLength, budget.Characters));
        budget.Characters -= result.Length;
        return result;
    }

    private static string LimitLogText(string text, int limit) => text.Length <= limit ? text : text[..limit];

    private static string RenderLogTemplate(string template, Dictionary<string, object> context)
    {
        var result = new StringBuilder(Math.Min(template.Length, LogMaxMessageLength));
        void Append(string text) => result.Append(text.AsSpan(0, Math.Min(text.Length, LogMaxMessageLength - result.Length)));
        for (var index = 0; index < template.Length && result.Length < LogMaxMessageLength;)
        {
            var current = template[index];
            if ((current is '{' or '}') && index + 1 < template.Length && template[index + 1] == current)
            {
                result.Append(current);
                index += 2;
                continue;
            }
            if (current == '{')
            {
                var end = index + 1;
                while (end < template.Length && end - index <= LogMaxKeyLength + 1 && template[end] is not ('{' or '}')) end++;
                if (end < template.Length && template[end] == '}' && end - index <= LogMaxKeyLength + 1)
                {
                    var key = template[(index + 1)..end];
                    if (context.TryGetValue(key, out var value)) Append(LogValueText(value));
                    else Append(template[index..(end + 1)]);
                    index = end + 1;
                    continue;
                }
            }
            result.Append(current);
            index++;
        }
        return result.ToString();
    }

    private static string LogValueText(object value) => value switch
    {
        string text => text,
        bool boolean => boolean ? "true" : "false",
        double number => number.ToString("R", CultureInfo.InvariantCulture),
        Dictionary<string, object> => "<table>",
        _ => "<unknown>"
    };

    private DynValue MakeLogContext(Dictionary<string, object>? context)
    {
        if (context is null) return DynValue.Nil;
        var result = new Table(script);
        foreach (var pair in context)
            result.Set(pair.Key, pair.Value switch
            {
                string text => DynValue.NewString(text),
                bool boolean => DynValue.NewBoolean(boolean),
                double number => DynValue.NewNumber(number),
                Dictionary<string, object> nested => MakeLogContext(nested),
                _ => DynValue.Nil
            });
        return DynValue.NewTable(result);
    }
}

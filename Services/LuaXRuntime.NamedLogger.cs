using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private const int MaxLocalNamedLoggers = 128;
    private const int MaxLocalLoggerPath = 256;
    private readonly Dictionary<string, WeakReference<LocalNamedLogger>> localNamedLoggers = new(StringComparer.Ordinal);

    private sealed class LoggerCallbacks(LocalNamedLogger owner) : Dictionary<string, List<ScriptCallback>>(StringComparer.Ordinal)
    {
        public LocalNamedLogger Owner { get; } = owner;
    }

    private sealed class LocalNamedLogger
    {
        public Table Instance { get; }
        public string FullPath { get; }
        public LocalNamedLogger? Parent { get; }
        public LoggerCallbacks Callbacks { get; }

        public LocalNamedLogger(Table instance, string path, LocalNamedLogger? parent)
        {
            Instance = instance;
            FullPath = path;
            Parent = parent;
            Callbacks = new LoggerCallbacks(this);
        }
    }

    private bool IsLiveNamedLogger(LocalNamedLogger logger) =>
        localNamedLoggers.TryGetValue(logger.FullPath, out var weak) && weak.TryGetTarget(out var current)
        && ReferenceEquals(current, logger);

    private DynValue GetNamedLogger(Table receiver, CallbackArguments args, LocalNamedLogger? parent)
    {
        var index = GetServiceMethodArgumentIndex(receiver, args);
        if (parent is not null && !IsLiveNamedLogger(parent))
            throw new ScriptRuntimeException("The logger is no longer live.");
        if (args.Count != index + 1 || args[index].Type != DataType.String
            || args[index].String.Length == 0 || args[index].String.Contains('.') || args[index].String.Any(char.IsControl))
            throw new ScriptRuntimeException("GetLogger expects a nonempty name segment without dots or control characters.");
        var name = args[index].String;
        var pathLength = (long)name.Length + (parent is null ? 0 : parent.FullPath.Length + 1);
        if (pathLength > MaxLocalLoggerPath)
            throw new ScriptRuntimeException("The local logger path limit has been exceeded.");
        var path = parent is null ? name : $"{parent.FullPath}.{name}";
        if (localNamedLoggers.TryGetValue(path, out var prior) && prior.TryGetTarget(out var existing))
            return DynValue.NewTable(existing.Instance);
        foreach (var key in localNamedLoggers.Where(pair => !pair.Value.TryGetTarget(out _)).Select(pair => pair.Key).ToArray())
            localNamedLoggers.Remove(key);
        if (localNamedLoggers.Count >= MaxLocalNamedLoggers)
            throw new ScriptRuntimeException("The local live logger limit has been exceeded.");

        var instance = new Table(script);
        var logger = new LocalNamedLogger(instance, path, parent);
        localNamedLoggers[path] = new WeakReference<LocalNamedLogger>(logger);
        runtimeTypeTags.Add(instance, new LuaXTypeTag("Logger"));
        instance.Set("Name", DynValue.NewString(name));
        instance.Set("FullPath", DynValue.NewString(path));
        instance.Set("GetLogger", DynValue.NewCallback((_, childArgs) => GetNamedLogger(instance, childArgs, logger)));
        instance.Set("Output", DynValue.NewCallback((_, logArgs) => StructuredLog(instance, logArgs, "MessageOutput", logger)));
        instance.Set("Info", DynValue.NewCallback((_, logArgs) => StructuredLog(instance, logArgs, "MessageInfo", logger)));
        instance.Set("Warn", DynValue.NewCallback((_, logArgs) => StructuredLog(instance, logArgs, "MessageWarning", logger)));
        instance.Set("Error", DynValue.NewCallback((_, logArgs) => StructuredLog(instance, logArgs, "MessageError", logger)));
        instance.Set("Log", DynValue.NewCallback((_, logArgs) => StructuredLog(instance, logArgs, "", logger, explicitSeverity: true)));
        var signal = new Table(script);
        runtimeTypeTags.Add(signal, new LuaXTypeTag("RBXScriptSignal"));
        signal.Set("Connect", DynValue.NewCallback((_, connectArgs) =>
        {
            var connectIndex = GetServiceMethodArgumentIndex(signal, connectArgs);
            return IsLiveNamedLogger(logger) && connectArgs.Count == connectIndex + 1
                ? ConnectScriptCallback(logger.Callbacks, "MessageOut", connectArgs[connectIndex], "Logger.MessageOut") : DynValue.Nil;
        }));
        signal.ReadOnly = true;
        instance.Set("MessageOut", DynValue.NewTable(signal));
        instance.ReadOnly = true;
        return DynValue.NewTable(instance);
    }

    private void ResetNamedLoggers()
    {
        foreach (var weak in localNamedLoggers.Values)
            if (weak.TryGetTarget(out var logger))
            {
                DisconnectCallbacksInRegistry(logger.Callbacks);
                logger.Callbacks.Clear();
            }
        localNamedLoggers.Clear();
    }

    private void RemoveNamedLoggerCallbacksOwnedBy(HashSet<string> scriptIds)
    {
        foreach (var weak in localNamedLoggers.Values)
            if (weak.TryGetTarget(out var logger))
                RemoveCallbacksOwnedBy(scriptIds, logger.Callbacks);
    }
}

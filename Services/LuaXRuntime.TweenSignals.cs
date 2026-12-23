using System.Runtime.CompilerServices;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private readonly List<WeakReference<TweenState>> trackedTweenStates = [];
    private readonly ConditionalWeakTable<ScheduledTask, BindableConnection> tweenScheduledConnections = new();

    private DynValue GetTweenEasingValue(Table service, CallbackArguments args)
    {
        var i = GetServiceMethodArgumentIndex(service, args);
        if (args.Count != i + 3 || args[i].Type != DataType.Number || !double.IsFinite(args[i].Number)
            || args[i + 1].Type != DataType.String || !IsPoseEasingStyle(args[i + 1].String)
            || args[i + 2].Type != DataType.String || !IsPoseEasingDirection(args[i + 2].String))
            throw new ScriptRuntimeException("GetValue expects a finite alpha, supported easing style, and easing direction.");
        return DynValue.NewNumber(ApplyTweenEasing((float)Math.Clamp(args[i].Number, 0, 1), args[i + 1].String, args[i + 2].String));
    }

    private Table CreateTweenSignal(List<BindableConnection> listeners)
    {
        var signal = new Table(script);
        runtimeTypeTags.Add(signal, new LuaXTypeTag("RBXScriptSignal"));
        signal.Set("Connect", DynValue.NewCallback((_, args) =>
        {
            var i = GetServiceMethodArgumentIndex(signal, args);
            if (currentGameScript is not { } owner || args.Count != i + 1 || args[i].Type != DataType.Function) return DynValue.Nil;
            var instance = new Table(script);
            runtimeTypeTags.Add(instance, new LuaXTypeTag("RBXScriptConnection"));
            var connection = new BindableConnection(owner, args[i], instance);
            instance.Set("Connected", DynValue.NewBoolean(true));
            instance.Set("Disconnect", DynValue.NewCallback((_, _) =>
            {
                connection.Disconnect();
                listeners.Remove(connection);
                return DynValue.Nil;
            }));
            listeners.Add(connection);
            return DynValue.NewTable(instance);
        }));
        return signal;
    }

    private void InstallTweenMetadata(TweenState state, Table infoTable, Table targetInstance)
    {
        var tween = state.Instance;
        tween.Set("IsA", DynValue.NewCallback((_, args) =>
        {
            var i = GetServiceMethodArgumentIndex(tween, args);
            return DynValue.NewBoolean(args.Count == i + 1 && args[i].Type == DataType.String
                && args[i].String is "Object" or "Instance" or "TweenBase" or "Tween");
        }));
        tween.Set("Completed", DynValue.NewTable(CreateTweenSignal(state.CompletedCallbacks)));
        var playbackSignal = CreateTweenSignal(state.PlaybackCallbacks);
        tween.Set("GetPropertyChangedSignal", DynValue.NewCallback((_, args) =>
        {
            var i = GetServiceMethodArgumentIndex(tween, args);
            return args.Count == i + 1 && args[i].Type == DataType.String && args[i].String == "PlaybackState"
                ? DynValue.NewTable(playbackSignal) : DynValue.Nil;
        }));
        var meta = new Table(script);
        meta.Set("__index", DynValue.NewCallback((_, args) =>
        {
            if (args.Count != 2 || args[1].Type != DataType.String) return DynValue.Nil;
            return args[1].String switch
            {
                "TweenInfo" => DynValue.NewTable(infoTable),
                "Instance" => DynValue.NewTable(targetInstance),
                "PlaybackState" => DynValue.NewString(state.PlaybackState),
                _ => DynValue.Nil
            };
        }));
        meta.Set("__newindex", DynValue.NewCallback((_, _) =>
            throw new ScriptRuntimeException("Tween properties are read-only.")));
        meta.ReadOnly = true;
        tween.MetaTable = meta;
        trackedTweenStates.RemoveAll(reference => !reference.TryGetTarget(out _));
        trackedTweenStates.Add(new WeakReference<TweenState>(state));
    }

    private void QueueTweenSignal(List<BindableConnection> listeners, params DynValue[] arguments)
    {
        foreach (var connection in listeners.ToArray())
        {
            if (!connection.Connected || !IsTaskOwnerActive(connection.Owner)) continue;
            var scheduled = new ScheduledTask(connection.Owner, script.CreateCoroutine(connection.Function), arguments, 0, true);
            tweenScheduledConnections.Add(scheduled, connection);
            scheduledTasks.Add(scheduled);
        }
    }

    private bool TweenSignalStillConnected(ScheduledTask scheduled)
    {
        if (!tweenScheduledConnections.TryGetValue(scheduled, out var connection)) return true;
        tweenScheduledConnections.Remove(scheduled);
        return connection.Connected;
    }

    private void DisconnectTweenListeners(HashSet<string>? owners = null)
    {
        foreach (var reference in trackedTweenStates.ToArray())
        {
            if (!reference.TryGetTarget(out var state))
            {
                trackedTweenStates.Remove(reference);
                continue;
            }
            foreach (var listeners in new[] { state.CompletedCallbacks, state.PlaybackCallbacks })
                foreach (var connection in listeners.Where(connection => owners is null || owners.Contains(connection.Owner.Id)).ToArray())
                {
                    connection.Disconnect();
                    listeners.Remove(connection);
                }
        }
        if (owners is null)
        {
            trackedTweenStates.Clear();
            tweenScheduledConnections.Clear();
        }
    }
}

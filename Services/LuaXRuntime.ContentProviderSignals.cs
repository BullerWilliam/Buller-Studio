using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private const int MaxContentWatches = 256;
    private const int MaxContentDispatch = 512;
    private const string ContentFailureKey = "failed";
    private sealed class ContentWatch(string reference, string status, Table signal)
    {
        public string Reference { get; } = reference;
        public string Key { get; } = "status:" + reference;
        public string LastStatus { get; set; } = status;
        public Table Signal { get; } = signal;
    }
    private sealed record ContentFetchEvent(ScriptCallback[] Callbacks, DynValue Argument);
    private readonly Dictionary<string, ContentWatch> contentWatches = new(StringComparer.Ordinal);
    private readonly Dictionary<string, List<ScriptCallback>> contentProviderCallbacks = new(StringComparer.Ordinal);
    private readonly Queue<ContentFetchEvent> contentEvents = new();
    private bool dispatchingContentEvents;

    private void InstallContentProviderSignals(Table service)
    {
        var failureSignal = new Table(script);
        runtimeTypeTags.Add(failureSignal, new LuaXTypeTag("RBXScriptSignal"));
        failureSignal.Set("Connect", DynValue.NewCallback((_, args) =>
        {
            var index = GetServiceMethodArgumentIndex(failureSignal, args);
            if (args.Count != index + 1 || args[index].Type != DataType.Function) return DynValue.Nil;
            return ConnectScriptCallback(contentProviderCallbacks, ContentFailureKey, args[index], "ContentProvider.AssetFetchFailed");
        }));
        failureSignal.ReadOnly = true;
        service.Set("AssetFetchFailed", DynValue.NewTable(failureSignal));
        service.Set("GetAssetFetchStatusChangedSignal", DynValue.NewCallback((_, args) =>
        {
            var index = GetServiceMethodArgumentIndex(service, args);
            if (args.Count != index + 1 || args[index].Type != DataType.String || args[index].String.Length is 0 or > 1024)
                throw new ScriptRuntimeException("GetAssetFetchStatusChangedSignal expects a nonempty content reference.");
            var reference = args[index].String;
            if (contentWatches.TryGetValue(reference, out var existing)) return DynValue.NewTable(existing.Signal);
            if (contentWatches.Count >= MaxContentWatches)
                throw new ScriptRuntimeException("Local ContentProvider supports up to 256 monitored content references.");
            var signal = new Table(script);
            runtimeTypeTags.Add(signal, new LuaXTypeTag("RBXScriptSignal"));
            var watch = new ContentWatch(reference, LocalContentAssetCache.Status(project, reference), signal);
            contentWatches.Add(reference, watch);
            signal.Set("Connect", DynValue.NewCallback((_, connectArgs) =>
            {
                var i = GetServiceMethodArgumentIndex(signal, connectArgs);
                if (connectArgs.Count != i + 1 || connectArgs[i].Type != DataType.Function) return DynValue.Nil;
                if (!contentProviderCallbacks.ContainsKey(watch.Key))
                    watch.LastStatus = LocalContentAssetCache.Status(project, reference);
                return ConnectScriptCallback(contentProviderCallbacks, watch.Key, connectArgs[i], "ContentProvider.AssetFetchStatusChanged");
            }));
            signal.ReadOnly = true;
            return DynValue.NewTable(signal);
        }));
    }

    private void RefreshContentWatches()
    {
        foreach (var watch in contentWatches.Values)
        {
            if (!contentProviderCallbacks.ContainsKey(watch.Key)) continue;
            var status = LocalContentAssetCache.Status(project, watch.Reference);
            if (status == watch.LastStatus) continue;
            watch.LastStatus = status;
            QueueContentEvent(watch.Key, status);
        }
        DrainContentEvents();
    }

    private void QueueContentEvent(string key, string argument)
    {
        if (contentEvents.Count >= MaxContentDispatch || !contentProviderCallbacks.TryGetValue(key, out var callbacks)) return;
        contentEvents.Enqueue(new ContentFetchEvent(callbacks.ToArray(), DynValue.NewString(argument)));
    }

    private void DrainContentEvents()
    {
        if (dispatchingContentEvents) return;
        dispatchingContentEvents = true;
        try
        {
            for (var processed = 0; processed < MaxContentDispatch && contentEvents.TryDequeue(out var pending); processed++)
                foreach (var callback in pending.Callbacks) StartConnectedInteractionCallback(callback, pending.Argument);
        }
        finally
        {
            contentEvents.Clear();
            dispatchingContentEvents = false;
        }
    }

    private void ResetContentProviderListeners()
    {
        DisconnectCallbacksInRegistry(contentProviderCallbacks);
        contentProviderCallbacks.Clear();
        contentEvents.Clear();
        dispatchingContentEvents = false;
    }
}

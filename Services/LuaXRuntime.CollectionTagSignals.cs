using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private readonly Dictionary<bool, List<BindableConnection>> globalTagCallbacks = [];

    private Table CreateGlobalTagSignal(bool added)
    {
        var signal = new Table(script);
        runtimeTypeTags.Add(signal, new LuaXTypeTag("RBXScriptSignal"));
        signal.Set("Connect", DynValue.NewCallback((_, args) =>
        {
            var i = GetServiceMethodArgumentIndex(signal, args);
            if (currentGameScript is not { } owner || args.Count != i + 1 || args[i].Type != DataType.Function) return DynValue.Nil;
            var connectionTable = new Table(script);
            runtimeTypeTags.Add(connectionTable, new LuaXTypeTag("RBXScriptConnection"));
            var connection = new BindableConnection(owner, args[i], connectionTable);
            connectionTable.Set("Connected", DynValue.NewBoolean(true));
            connectionTable.Set("Disconnect", DynValue.NewCallback((_, _) =>
            {
                connection.Disconnect();
                if (globalTagCallbacks.TryGetValue(added, out var current)) current.Remove(connection);
                return DynValue.Nil;
            }));
            if (!globalTagCallbacks.TryGetValue(added, out var callbacks)) globalTagCallbacks[added] = callbacks = [];
            callbacks.Add(connection);
            return DynValue.NewTable(connectionTable);
        }));
        return signal;
    }

    private bool HasGlobalTagListeners(bool added) =>
        globalTagCallbacks.TryGetValue(added, out var listeners) && listeners.Any(connection => connection.Connected);

    private void QueueGlobalTagTransition(string tag, bool added)
    {
        if (!globalTagCallbacks.TryGetValue(added, out var listeners)) return;
        foreach (var connection in listeners.ToArray())
            if (connection.Connected && IsTaskOwnerActive(connection.Owner))
                scheduledTasks.Add(new ScheduledTask(connection.Owner, script.CreateCoroutine(connection.Function),
                    [DynValue.NewString(tag)], 0, true) { SourceConnection = connection });
    }

    private void CheckSingleGlobalTagTransition(SceneNode node, string tag, bool added)
    {
        if (!HasGlobalTagListeners(added)) return;
        if (!GameProjectStore.Flatten(project).Any(item => !ReferenceEquals(item, node) && item.Tags.Contains(tag, StringComparer.Ordinal)))
            QueueGlobalTagTransition(tag, added);
    }

    private void CheckSubtreeGlobalTagTransitions(SceneNode[] subtree, bool added)
    {
        if (!HasGlobalTagListeners(added)) return;
        var excluded = subtree.Select(node => node.Id).ToHashSet(StringComparer.Ordinal);
        var outsideTags = GameProjectStore.Flatten(project)
            .Where(node => !excluded.Contains(node.Id))
            .SelectMany(node => node.Tags)
            .ToHashSet(StringComparer.Ordinal);
        foreach (var tag in subtree.SelectMany(node => node.Tags).Distinct(StringComparer.Ordinal))
            if (!outsideTags.Contains(tag)) QueueGlobalTagTransition(tag, added);
    }

    private void ClearGlobalTagListeners()
    {
        foreach (var listeners in globalTagCallbacks.Values)
            foreach (var connection in listeners) connection.Disconnect();
        globalTagCallbacks.Clear();
    }

    private void RemoveGlobalTagListenersOwnedBy(HashSet<string> owners)
    {
        foreach (var listeners in globalTagCallbacks.Values)
            foreach (var connection in listeners.Where(connection => owners.Contains(connection.Owner.Id)).ToArray())
            {
                connection.Disconnect();
                listeners.Remove(connection);
            }
    }
}

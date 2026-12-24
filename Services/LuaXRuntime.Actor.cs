using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private readonly Dictionary<(string Actor, string Topic), List<BindableConnection>> localActorSubscriptions = new();

    private SceneNode? LocalActorFor(SceneNode? node)
    {
        for (var current = node; current is not null; current = FindParentNode(current))
            if (current.Type == "Actor") return current;
        return null;
    }

    private DynValue GetLocalActor(SceneNode node) => LocalActorFor(node) is { } actor && instances.TryGetValue(actor.Id, out var table)
        ? DynValue.NewTable(table) : DynValue.Nil;

    private bool ActorConnectionActive(string actorId, BindableConnection connection) =>
        connection.Connected && IsTaskOwnerActive(connection.Owner) && LocalActorFor(FindScriptNode(connection.Owner.Id))?.Id == actorId;

    private void PruneActorSubscriptions()
    {
        foreach (var (key, connections) in localActorSubscriptions.ToArray())
        {
            foreach (var connection in connections.Where(connection => !ActorConnectionActive(key.Actor, connection)).ToArray())
            {
                connection.Disconnect(); connections.Remove(connection);
            }
            if (connections.Count == 0) localActorSubscriptions.Remove(key);
        }
    }

    private void ClearLocalActorSubscriptions()
    {
        foreach (var connections in localActorSubscriptions.Values)
            foreach (var connection in connections) connection.Disconnect();
        localActorSubscriptions.Clear();
    }

    private void RemoveLocalActorSubscriptions(HashSet<string> ids, bool removeActors)
    {
        foreach (var (key, connections) in localActorSubscriptions.ToArray())
        {
            foreach (var connection in connections.Where(connection => ids.Contains(connection.Owner.Id) || removeActors && ids.Contains(key.Actor)).ToArray())
            {
                connection.Disconnect(); connections.Remove(connection);
            }
            if (connections.Count == 0) localActorSubscriptions.Remove(key);
        }
    }

    private string LocalActorTopic(DynValue value)
    {
        if (value.Type != DataType.String || string.IsNullOrEmpty(value.String) || value.String.Length > 1024)
            throw new ScriptRuntimeException("Expected a nonempty actor message topic.");
        return value.String;
    }

    private DynValue CopyActorMessageValue(DynValue value, HashSet<Table> active, int depth, ref int remaining)
    {
        if (--remaining < 0 || depth > 32) throw new ScriptRuntimeException("Actor message is too complex.");
        if (value.IsNil() || value.Type is DataType.Boolean or DataType.String || value.Type == DataType.Number && double.IsFinite(value.Number)) return value;
        if (value.Type != DataType.Table) throw new ScriptRuntimeException("Unsupported actor message value.");
        if (ReadLiveInstance(value) is not null) return value;
        if (TryReadContrastColor(value, out var color)) return CreateColor(color[0], color[1], color[2]);
        if (TryReadAttributeValue(value, out var attribute)) return AttributeValueToLua(attribute);
        if (GetLuaXTypeName(value) != "table") throw new ScriptRuntimeException("Unsupported typed actor message value.");
        if (!active.Add(value.Table)) throw new ScriptRuntimeException("Actor messages cannot contain cyclic tables.");
        var copy = new Table(script);
        foreach (var pair in value.Table.Pairs)
        {
            if (pair.Key.Type is not (DataType.String or DataType.Number or DataType.Boolean)) throw new ScriptRuntimeException("Unsupported actor message table key.");
            copy.Set(pair.Key, CopyActorMessageValue(pair.Value, active, depth + 1, ref remaining));
        }
        active.Remove(value.Table);
        return DynValue.NewTable(copy);
    }

    private DynValue[] CopyActorMessage(DynValue[] payload)
    {
        var copy = new DynValue[payload.Length];
        var remaining = 8192;
        for (var i = 0; i < payload.Length; i++)
            copy[i] = CopyActorMessageValue(payload[i], new HashSet<Table>(), 0, ref remaining);
        return copy;
    }

    private void InstallLocalActor(SceneNode actor, Table instance)
    {
        instance.Set("BindToMessage", DynValue.NewCallback((_, args) =>
        {
            if (!IsLiveInstance(actor, instance)) return DynValue.Nil;
            var index = GetInstanceMethodArgumentIndex(actor, args);
            if (args.Count != index + 2 || args[index + 1].Type != DataType.Function)
                throw new ScriptRuntimeException("BindToMessage expects a topic and callback.");
            if (currentGameScript is not { } owner || !IsTaskOwnerActive(owner) || LocalActorFor(FindScriptNode(owner.Id))?.Id != actor.Id)
                throw new ScriptRuntimeException("BindToMessage requires a script in this Actor.");
            var key = (actor.Id, LocalActorTopic(args[index]));
            PruneActorSubscriptions();
            if (localActorSubscriptions.Values.Sum(list => list.Count) >= 1024) throw new ScriptRuntimeException("Actor subscription limit reached.");
            var table = new Table(script);
            runtimeTypeTags.Add(table, new LuaXTypeTag("RBXScriptConnection"));
            var connection = new BindableConnection(owner,args[index+1],table);
            table.Set("Connected",DynValue.True);
            table.Set("Disconnect",DynValue.NewCallback((_, _) =>
            {
                connection.Disconnect();
                if (localActorSubscriptions.TryGetValue(key,out var active))
                {
                    active.Remove(connection);
                    if (active.Count == 0) localActorSubscriptions.Remove(key);
                }
                return DynValue.Nil;
            }));
            if (!localActorSubscriptions.TryGetValue(key, out var connections)) localActorSubscriptions[key] = connections = [];
            connections.Add(connection);
            return DynValue.NewTable(table);
        }));
        instance.Set("SendMessage", DynValue.NewCallback((_, args) =>
        {
            if (!IsLiveInstance(actor, instance)) return DynValue.Nil;
            var index = GetInstanceMethodArgumentIndex(actor, args);
            if (args.Count <= index || args.Count > index + 257) throw new ScriptRuntimeException("SendMessage expects a topic and a bounded tuple.");
            var key = (actor.Id, LocalActorTopic(args[index]));
            var payload = CopyActorMessage(Enumerable.Range(index + 1, args.Count - index - 1).Select(i => args[i]).ToArray());
            PruneActorSubscriptions();
            if (!localActorSubscriptions.TryGetValue(key, out var connections)) return DynValue.Nil;
            if (scheduledTasks.Count + connections.Count > 2048) throw new ScriptRuntimeException("Actor delivery queue limit reached.");
            foreach (var connection in connections.ToArray())
                scheduledTasks.Add(new ScheduledTask(connection.Owner,script.CreateCoroutine(connection.Function),CopyActorMessage(payload),0,true) { SourceConnection=connection });
            return DynValue.Nil;
        }));
    }
}

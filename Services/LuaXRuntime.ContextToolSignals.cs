using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private SceneNode? localContextCharacter;
    private Dictionary<SceneNode, Table> localContextTools = new(ReferenceEqualityComparer.Instance);

    private void InstallLocalContextToolSignals(Table service)
    {
        service.Set("GetCurrentLocalToolIcon", DynValue.NewCallback((_, args) => ReadCurrentLocalToolIcon(service, args)));
        foreach (var eventName in new[] { "LocalToolEquipped", "LocalToolUnequipped" })
        {
            var signal = new Table(script);
            runtimeTypeTags.Add(signal, new LuaXTypeTag("RBXScriptSignal"));
            signal.Set("Connect", DynValue.NewCallback((_, args) =>
            {
                var index = GetServiceMethodArgumentIndex(signal, args);
                if (currentGameScript is not { } owner || !IsClientScriptContext(FindScriptNode(owner.Id))
                    || !IsTaskOwnerActive(owner) || args.Count != index + 1 || args[index].Type != DataType.Function)
                    return DynValue.Nil;
                var key = "@ContextActionService::" + eventName;
                var connectionTable = new Table(script);
                runtimeTypeTags.Add(connectionTable, new LuaXTypeTag("RBXScriptConnection"));
                var connection = new BindableConnection(owner, args[index], connectionTable);
                connectionTable.Set("Connected", DynValue.True);
                connectionTable.Set("Disconnect", DynValue.NewCallback((_, _) =>
                {
                    connection.Disconnect();
                    if (bindableEventCallbacks.TryGetValue(key, out var current)) current.Remove(connection);
                    return DynValue.Nil;
                }));
                if (!bindableEventCallbacks.TryGetValue(key, out var callbacks)) bindableEventCallbacks[key] = callbacks = [];
                callbacks.Add(connection);
                return DynValue.NewTable(connectionTable);
            }));
            signal.ReadOnly = true;
            service.Set(eventName, DynValue.NewTable(signal));
        }
    }

    private DynValue ReadCurrentLocalToolIcon(Table service, CallbackArguments args)
    {
        if (args.Count != GetServiceMethodArgumentIndex(service, args))
            throw new ScriptRuntimeException("GetCurrentLocalToolIcon expects no arguments.");
        if (currentGameScript is not { } owner || !IsClientScriptContext(FindScriptNode(owner.Id)) || !IsTaskOwnerActive(owner)
            || GetLocalPlayerNode() is not { } player || FindNode(player.Character) is not { } character
            || !SceneNodeTypes.IsModel(character) || !IsAttached(character) || !instances.ContainsKey(character.Id))
            return DynValue.Nil;
        var tools = character.Children.Where(child => child.Type == "Tool" && instances.TryGetValue(child.Id, out var table)
            && IsLiveInstance(child, table)).ToArray();
        var tool = tools.FirstOrDefault(child => equippedToolIds.Contains(child.Id)) ?? tools.FirstOrDefault();
        if (tool is null || !instances.TryGetValue(tool.Id, out var instance)) return DynValue.Nil;
        var pending = instance.Get("TextureId");
        return pending.Type == DataType.String ? pending : DynValue.NewString(tool.Texture);
    }

    private void RefreshLocalContextTools(bool emit = true)
    {
        var previousCharacter = localContextCharacter;
        var previous = localContextTools;
        var current = new Dictionary<SceneNode, Table>(ReferenceEqualityComparer.Instance);
        localContextCharacter = null;
        if (GetLocalPlayerNode() is { } player && FindNode(player.Character) is { } character
            && SceneNodeTypes.IsModel(character) && IsAttached(character) && instances.ContainsKey(character.Id))
        {
            localContextCharacter = character;
            foreach (var child in character.Children)
                if (child.Type == "Tool" && instances.TryGetValue(child.Id, out var toolInstance)) current.TryAdd(child, toolInstance);
        }
        localContextTools = current;
        if (!emit || !ReferenceEquals(previousCharacter, localContextCharacter) || localContextCharacter is null) return;
        foreach (var (tool, table) in previous)
            if (!current.TryGetValue(tool, out var next) || !ReferenceEquals(next, table)) QueueLocalContextTool("LocalToolUnequipped", table);
        foreach (var (tool, table) in current)
            if (!previous.TryGetValue(tool, out var old) || !ReferenceEquals(old, table)) QueueLocalContextTool("LocalToolEquipped", table);
    }

    private void QueueLocalContextTool(string eventName, Table tool)
    {
        if (!bindableEventCallbacks.TryGetValue("@ContextActionService::" + eventName, out var callbacks)) return;
        foreach (var connection in callbacks.ToArray())
        {
            if (!connection.Connected || !IsTaskOwnerActive(connection.Owner) || !IsClientScriptContext(FindScriptNode(connection.Owner.Id))) continue;
            scheduledTasks.Add(new ScheduledTask(connection.Owner, script.CreateCoroutine(connection.Function),
                [DynValue.NewTable(tool)], 0, true) { SourceConnection = connection });
        }
    }
}

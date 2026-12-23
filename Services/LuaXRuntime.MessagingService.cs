using System.Text;
using System.Text.Json;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private readonly Dictionary<string, List<BindableConnection>> localMessagingSubscriptions = new(StringComparer.Ordinal);

    private Table CreateLocalMessagingService()
    {
        var service = new Table(script);
        runtimeTypeTags.Add(service, new LuaXTypeTag("MessagingService"));
        service.Set("Name", DynValue.NewString("MessagingService"));
        service.Set("ClassName", DynValue.NewString("MessagingService"));
        service.Set("IsA", DynValue.NewCallback((_, args) =>
        {
            var i = GetServiceMethodArgumentIndex(service, args);
            return DynValue.NewBoolean(args.Count == i+1 && args[i].Type == DataType.String && args[i].String is "Instance" or "MessagingService");
        }));
        service.Set("SubscribeAsync", DynValue.NewCallback((_, args) =>
        {
            var i = GetServiceMethodArgumentIndex(service, args);
            if (currentGameScript is not { } owner || !IsTaskOwnerActive(owner) || IsClientScriptContext(FindScriptNode(owner.Id)))
                throw new ScriptRuntimeException("MessagingService subscriptions require a local server script.");
            if (args.Count != i+2 || args[i+1].Type != DataType.Function)
                throw new ScriptRuntimeException("SubscribeAsync expects a topic and callback.");
            var topic = LocalMessagingTopic(args[i]);
            PruneLocalMessagingSubscriptions();
            if (localMessagingSubscriptions.Values.Sum(items => items.Count) >= 128)
                throw new ScriptRuntimeException("Local messaging subscription limit reached.");
            var table = new Table(script);
            runtimeTypeTags.Add(table, new LuaXTypeTag("RBXScriptConnection"));
            var connection = new BindableConnection(owner,args[i+1],table);
            table.Set("Connected",DynValue.True);
            table.Set("Disconnect",DynValue.NewCallback((_, _) =>
            {
                connection.Disconnect();
                if (localMessagingSubscriptions.TryGetValue(topic,out var active))
                {
                    active.Remove(connection);
                    if (active.Count == 0) localMessagingSubscriptions.Remove(topic);
                }
                return DynValue.Nil;
            }));
            if (!localMessagingSubscriptions.TryGetValue(topic,out var listeners))
                localMessagingSubscriptions[topic] = listeners = [];
            listeners.Add(connection);
            return DynValue.NewTable(table);
        }));
        service.Set("PublishAsync", DynValue.NewCallback((_, args) =>
        {
            var i = GetServiceMethodArgumentIndex(service,args);
            if (currentGameScript is not { } owner || !IsTaskOwnerActive(owner) || IsClientScriptContext(FindScriptNode(owner.Id)))
                throw new ScriptRuntimeException("MessagingService publishing requires a local server script.");
            if (args.Count != i+2) throw new ScriptRuntimeException("PublishAsync expects a topic and payload.");
            var topic = LocalMessagingTopic(args[i]);
            var json = EncodeLocalMemoryValue(args[i+1]);
            if (Encoding.UTF8.GetByteCount(json) > 1024) throw new ScriptRuntimeException("Local messaging payload exceeds 1 KiB.");
            PruneLocalMessagingSubscriptions();
            if (!localMessagingSubscriptions.TryGetValue(topic,out var listeners)) return DynValue.Nil;
            if (scheduledTasks.Count + listeners.Count > 2048) throw new ScriptRuntimeException("Local messaging delivery queue limit reached.");
            var sent = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            using var document = JsonDocument.Parse(json);
            foreach (var connection in listeners.ToArray())
            {
                var message = new Table(script);
                message.Set("Data",JsonElementToDynValue(document.RootElement));
                message.Set("Sent",DynValue.NewNumber(sent));
                scheduledTasks.Add(new ScheduledTask(connection.Owner,script.CreateCoroutine(connection.Function),
                    [DynValue.NewTable(message)],0,true) { SourceConnection=connection });
            }
            return DynValue.Nil;
        }));
        service.ReadOnly = true;
        return service;
    }

    private static string LocalMessagingTopic(DynValue value)
    {
        if (value.Type != DataType.String || string.IsNullOrEmpty(value.String) || Encoding.UTF8.GetByteCount(value.String) > 80)
            throw new ScriptRuntimeException("The local messaging topic must be a nonempty string of at most 80 UTF-8 bytes.");
        return value.String;
    }

    private void PruneLocalMessagingSubscriptions()
    {
        foreach (var (topic,listeners) in localMessagingSubscriptions.ToArray())
        {
            foreach (var connection in listeners.Where(connection => !connection.Connected || !IsTaskOwnerActive(connection.Owner)).ToArray())
            {
                connection.Disconnect();
                listeners.Remove(connection);
            }
            if (listeners.Count == 0) localMessagingSubscriptions.Remove(topic);
        }
    }

    private void ClearLocalMessagingSubscriptions()
    {
        foreach (var listeners in localMessagingSubscriptions.Values)
            foreach (var connection in listeners) connection.Disconnect();
        localMessagingSubscriptions.Clear();
    }

    private void RemoveLocalMessagingSubscriptionsOwnedBy(HashSet<string> owners)
    {
        foreach (var (topic,listeners) in localMessagingSubscriptions.ToArray())
        {
            foreach (var connection in listeners.Where(connection => owners.Contains(connection.Owner.Id)).ToArray())
            {
                connection.Disconnect();
                listeners.Remove(connection);
            }
            if (listeners.Count == 0) localMessagingSubscriptions.Remove(topic);
        }
    }
}

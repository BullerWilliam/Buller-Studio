using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private readonly Dictionary<string, List<ScriptCallback>> textBoxFocusServiceCallbacks = new(StringComparer.Ordinal);
    private sealed record FocusNotification(ScriptCallback[] Individual, ScriptCallback[] Service, DynValue Box, bool Focused, bool EnterPressed);
    private readonly Queue<FocusNotification> focusNotifications = new();
    private const int MaxFocusNotifications = 128;
    private bool dispatchingFocusNotifications;
    private long focusRevision;

    private Table CreateTextBoxFocusServiceSignal(string eventName)
    {
        var signal = new Table(script);
        runtimeTypeTags.Add(signal, new LuaXTypeTag("RBXScriptSignal"));
        signal.Set("Connect", DynValue.NewCallback((_, args) =>
        {
            var index = GetServiceMethodArgumentIndex(signal, args);
            if (args.Count != index + 1 || args[index].Type != DataType.Function) return DynValue.Nil;
            return ConnectScriptCallback(textBoxFocusServiceCallbacks, eventName, args[index], $"UserInputService.{eventName}");
        }));
        signal.ReadOnly = true;
        return signal;
    }

    private void ApplyGuiTextFocus(string nodeId, string eventName, bool enterPressed)
    {
        if (eventName == "FocusLost")
        {
            ReleaseTrackedTextBoxFocus(nodeId, enterPressed);
            return;
        }
        if (eventName != "Focused" || focusedTextBoxIds.Contains(nodeId)
            || FindScriptNode(nodeId) is not { Type: "TextBox" } candidate || !IsAttached(candidate)
            || !instances.TryGetValue(nodeId, out var instance)) return;
        if (focusedTextBoxIds.FirstOrDefault() is { } previousId)
        {
            var expectedRevision = focusRevision + 1;
            ReleaseTrackedTextBoxFocus(previousId, false);
            if (focusRevision != expectedRevision) return;
        }
        if (!IsAttached(candidate) || !IsLiveInstance(candidate, instance) || focusedTextBoxIds.Count != 0) return;
        var previousContent=LocalContentText(candidate,candidate.Text);
        focusedTextBoxIds.Add(nodeId);
        focusRevision++;
        var nextContent=LocalContentText(candidate,candidate.Text);
        if(previousContent!=nextContent)NotifyPropertyChanged(candidate,"ContentText",DynValue.NewString(nextContent));
        QueueTextBoxFocusNotification(nodeId, instance, true, false, true);
        DrainTextBoxFocusNotifications();
    }

    private void ReleaseTrackedTextBoxFocus(string nodeId, bool enterPressed, bool drain = true)
    {
        var node=FindScriptNode(nodeId);
        var previousContent=node is {Type:"TextBox"}?LocalContentText(node,node.Text):null;
        if (!focusedTextBoxIds.Remove(nodeId)) return;
        focusRevision++;
        if(previousContent is not null&&node is not null&&instances.ContainsKey(nodeId))
        {
            var nextContent=LocalContentText(node,node.Text);
            if(previousContent!=nextContent)NotifyPropertyChanged(node,"ContentText",DynValue.NewString(nextContent));
        }
        if (instances.TryGetValue(nodeId, out var instance))
            QueueTextBoxFocusNotification(nodeId, instance, false, enterPressed, true);
        if (drain) DrainTextBoxFocusNotifications();
    }

    private void ReleaseDetachedTextBoxFocus(bool drain)
    {
        foreach (var id in focusedTextBoxIds.ToArray())
            if (FindScriptNode(id) is not { Type: "TextBox" } node || !IsAttached(node))
                ReleaseTrackedTextBoxFocus(id, false, drain: false);
        if (drain) DrainTextBoxFocusNotifications();
    }

    private Table[] RemoveDestroyedTextBoxFocus(HashSet<string> removedIds)
    {
        var released = new List<Table>();
        foreach (var id in focusedTextBoxIds.Where(removedIds.Contains).ToArray())
        {
            focusedTextBoxIds.Remove(id);
            focusRevision++;
            if (instances.TryGetValue(id, out var instance)) released.Add(instance);
        }
        return released.ToArray();
    }

    private void NotifyDestroyedTextBoxFocus(Table[] released)
    {
        foreach (var instance in released)
            QueueTextBoxFocusNotification(string.Empty, instance, false, false, false);
        DrainTextBoxFocusNotifications();
    }

    private void QueueTextBoxFocusNotification(string nodeId, Table instance, bool focused, bool enterPressed, bool includeIndividual)
    {
        if (focusNotifications.Count >= MaxFocusNotifications) return;
        var individualName = focused ? "Focused" : "FocusLost";
        var serviceName = focused ? "TextBoxFocused" : "TextBoxFocusReleased";
        var individual = includeIndividual && guiTextFocusCallbacks.TryGetValue(nodeId, out var listeners)
            ? listeners.Where(callback => callback.Name == individualName).ToArray() : [];
        var service = textBoxFocusServiceCallbacks.TryGetValue(serviceName, out var global) ? global.ToArray() : [];
        if (individual.Length == 0 && service.Length == 0) return;
        focusNotifications.Enqueue(new FocusNotification(individual, service, DynValue.NewTable(instance), focused, enterPressed));
    }

    private void DrainTextBoxFocusNotifications()
    {
        if (dispatchingFocusNotifications) return;
        dispatchingFocusNotifications = true;
        try
        {
            for (var processed = 0; processed < MaxFocusNotifications && focusNotifications.TryDequeue(out var notification); processed++)
            {
                var arguments = notification.Focused ? Array.Empty<DynValue>() : [DynValue.NewBoolean(notification.EnterPressed)];
                foreach (var callback in notification.Individual) StartConnectedInteractionCallback(callback, arguments);
                foreach (var callback in notification.Service)
                    if (IsClientScriptContext(FindScriptNode(callback.GameScript.Id)))
                        StartConnectedInteractionCallback(callback, notification.Box);
            }
        }
        finally
        {
            focusNotifications.Clear();
            dispatchingFocusNotifications = false;
        }
    }

    private void ResetTextBoxFocusSignals()
    {
        DisconnectCallbacksInRegistry(textBoxFocusServiceCallbacks);
        textBoxFocusServiceCallbacks.Clear();
        focusNotifications.Clear();
        dispatchingFocusNotifications = false;
        focusRevision++;
    }
}

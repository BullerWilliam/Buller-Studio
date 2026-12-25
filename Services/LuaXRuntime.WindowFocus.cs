using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private bool windowFocused;
    private bool processingWindowFocus;
    private const int MaxWindowFocusNotifications = 128;
    private readonly Dictionary<string, List<ScriptCallback>> windowFocusCallbacks = new(StringComparer.Ordinal);
    private readonly Queue<ScriptCallback[]> windowFocusNotifications = new();

    private Table CreateWindowFocusSignal(string eventName)
    {
        var signal = new Table(script);
        runtimeTypeTags.Add(signal, new LuaXTypeTag("RBXScriptSignal"));
        signal.Set("Connect", DynValue.NewCallback((_, args) =>
        {
            var index = GetServiceMethodArgumentIndex(signal, args);
            if (args.Count != index + 1 || args[index].Type != DataType.Function) return DynValue.Nil;
            return ConnectScriptCallback(windowFocusCallbacks, eventName, args[index], $"UserInputService.{eventName}");
        }));
        signal.ReadOnly = true;
        return signal;
    }

    public void SetWindowFocused(bool focused)
    {
        var outer = !processingWindowFocus;
        processingWindowFocus = true;
        try
        {
            if (windowFocused != focused)
            {
                windowFocused = focused;
                var eventName = focused ? "WindowFocused" : "WindowFocusReleased";
                if (windowFocusNotifications.Count < MaxWindowFocusNotifications
                    && windowFocusCallbacks.TryGetValue(eventName, out var callbacks))
                    windowFocusNotifications.Enqueue(callbacks.ToArray());
            }
            if (!focused)
            {
                mouseDelta = [0, 0];
                CancelLocalGuiSecondaryPress();
                CancelLocalGuiPrimaryPress();
                CancelLocalSelectedActivations();
                localActiveGuiDragIds.Clear();
                CancelLocalGuiMouseButtons();
                ReleaseAllPressedKeys();
            }
            if (!outer) return;
            for (var processed = 0; processed < MaxWindowFocusNotifications && windowFocusNotifications.TryDequeue(out var pending); processed++)
                foreach (var callback in pending)
                    if (IsClientScriptContext(FindScriptNode(callback.GameScript.Id)))
                        StartConnectedInteractionCallback(callback);
        }
        finally
        {
            if (outer)
            {
                windowFocusNotifications.Clear();
                processingWindowFocus = false;
            }
        }
    }

    private void ResetWindowFocusListeners()
    {
        DisconnectCallbacksInRegistry(windowFocusCallbacks);
        windowFocusCallbacks.Clear();
        windowFocusNotifications.Clear();
        processingWindowFocus = false;
    }
}

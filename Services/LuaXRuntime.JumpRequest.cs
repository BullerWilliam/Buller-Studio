using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private bool pendingAcceptedKeyboardJump;
    private readonly Dictionary<string, List<ScriptCallback>> jumpRequestCallbacks = new(StringComparer.Ordinal);

    private Table CreateJumpRequestSignal()
    {
        var signal = new Table(script);
        runtimeTypeTags.Add(signal, new LuaXTypeTag("RBXScriptSignal"));
        signal.Set("Connect", DynValue.NewCallback((_, args) =>
        {
            var index = GetServiceMethodArgumentIndex(signal, args);
            if (args.Count != index + 1 || args[index].Type != DataType.Function) return DynValue.Nil;
            return ConnectScriptCallback(jumpRequestCallbacks, "JumpRequest", args[index], "UserInputService.JumpRequest");
        }));
        signal.ReadOnly = true;
        return signal;
    }

    public bool NotifyAcceptedKeyboardJump()
    {
        if (!pendingAcceptedKeyboardJump) return false;
        pendingAcceptedKeyboardJump = false;
        if (pressedInputTypes.GetValueOrDefault("Space") != "Keyboard"
            || GetLocalPlayerNode() is not { } player
            || ReadLiveInstance(GetCharacterValue(player)) is not { Type: "Model" } character || !IsAttached(character))
            return false;
        if (jumpRequestCallbacks.TryGetValue("JumpRequest", out var callbacks))
            foreach (var callback in callbacks.ToArray())
                if (IsClientScriptContext(FindScriptNode(callback.GameScript.Id)))
                    StartConnectedInteractionCallback(callback);
        return true;
    }

    private void ResetJumpRequestListeners()
    {
        pendingAcceptedKeyboardJump = false;
        DisconnectCallbacksInRegistry(jumpRequestCallbacks);
        jumpRequestCallbacks.Clear();
    }
}

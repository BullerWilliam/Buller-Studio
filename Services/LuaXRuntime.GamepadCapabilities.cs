using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private readonly HashSet<string> localGamepadSupportedKeys = new(StringComparer.Ordinal);

    public void SetLocalGamepadCapabilities(bool available,IEnumerable<string> supportedKeys)
    {
        localGamepadSupportedKeys.Clear();
        if (available)
            foreach (var key in supportedKeys)
                if (LocalGamepadInputs.Contains(key,StringComparer.Ordinal)) localGamepadSupportedKeys.Add(key);
        UpdateLocalGamepadAvailability(available);
    }

    private void InstallLocalGamepadCapabilityMethods(Table service)
    {
        void RequireClient()
        {
            if (currentGameScript is not { } owner || !IsClientScriptContext(FindScriptNode(owner.Id)) || !IsTaskOwnerActive(owner))
                throw new ScriptRuntimeException("Gamepad capability queries require a client script.");
        }
        service.Set("GamepadSupports", DynValue.NewCallback((_,args) =>
        {
            RequireClient();
            var i = GetServiceMethodArgumentIndex(service,args);
            if (args.Count != i+2 || !ReadGamepadType(args[i],out var type) || args[i+1].Type != DataType.String
                || !SupportedKeyCodes.Contains(args[i+1].String,StringComparer.Ordinal))
                throw new ScriptRuntimeException("GamepadSupports expects a gamepad input type and key code.");
            return DynValue.NewBoolean(type == "Gamepad1" && gamepadAvailable && localGamepadSupportedKeys.Contains(args[i+1].String));
        }));
        service.Set("GetSupportedGamepadKeyCodes", DynValue.NewCallback((_,args) =>
        {
            RequireClient();
            var i = GetServiceMethodArgumentIndex(service,args);
            if (args.Count != i+1 || !ReadGamepadType(args[i],out var type))
                throw new ScriptRuntimeException("GetSupportedGamepadKeyCodes expects a gamepad input type.");
            var result = new Table(script);
            if (type == "Gamepad1" && gamepadAvailable)
            {
                var index = 1;
                foreach (var key in LocalGamepadInputs)
                    if (localGamepadSupportedKeys.Contains(key)) result.Set(index++,DynValue.NewString(key));
            }
            return DynValue.NewTable(result);
        }));
    }
}

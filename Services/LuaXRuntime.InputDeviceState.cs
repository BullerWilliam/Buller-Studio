using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private readonly HashSet<string> pressedMouseButtons = new(StringComparer.Ordinal);
    private string lastInputType = "None";
    private bool gamepadAvailable;
    private bool localNavigationGamepadEnabled = true;

    private static bool IsMouseButtonType(string? type) => type is "MouseButton1" or "MouseButton2" or "MouseButton3";

    private void InstallInputDeviceStateMethods(Table service)
    {
        service.Set("GamepadConnected", DynValue.NewTable(CreateUserInputSignal("GamepadConnected")));
        service.Set("GamepadDisconnected", DynValue.NewTable(CreateUserInputSignal("GamepadDisconnected")));
        service.Set("LastInputTypeChanged", DynValue.NewTable(CreateUserInputSignal("LastInputTypeChanged")));
        service.Set("GetLastInputType", DynValue.NewCallback((_, args) =>
        {
            RequireNoInputArguments(service, args);
            return DynValue.NewString(lastInputType);
        }));
        service.Set("IsMouseButtonPressed", DynValue.NewCallback((_, args) =>
        {
            var i = GetServiceMethodArgumentIndex(service, args);
            if (args.Count != i + 1 || args[i].Type != DataType.String || !IsMouseButtonType(args[i].String))
                throw new ScriptRuntimeException("IsMouseButtonPressed expects a mouse button input type.");
            return DynValue.NewBoolean(pressedMouseButtons.Contains(args[i].String));
        }));
        service.Set("GetMouseButtonsPressed", DynValue.NewCallback((_, args) =>
        {
            RequireNoInputArguments(service, args);
            var result = new Table(script);
            var n = 1;
            foreach (var type in pressedMouseButtons.OrderBy(value => value, StringComparer.Ordinal))
                result.Set(n++, DynValue.NewTable(CreateInputObject("Unknown", "Begin", type)));
            return DynValue.NewTable(result);
        }));
        service.Set("GetGamepadState", DynValue.NewCallback((_, args) => GetLocalGamepadState(service, args)));
        InstallLocalGamepadCapabilityMethods(service);
        service.Set("GetConnectedGamepads", DynValue.NewCallback((_, args) =>
        {
            RequireNoInputArguments(service, args);
            var result = new Table(script);
            if (gamepadAvailable) result.Set(1, DynValue.NewString("Gamepad1"));
            return DynValue.NewTable(result);
        }));
        service.Set("IsNavigationGamepad", DynValue.NewCallback((_, args) =>
        {
            var i = GetServiceMethodArgumentIndex(service, args);
            if (args.Count != i + 1 || args[i].Type != DataType.String)
                throw new ScriptRuntimeException("IsNavigationGamepad expects a gamepad input type.");
            return DynValue.NewBoolean(args[i].String == "Gamepad1" && gamepadAvailable && localNavigationGamepadEnabled);
        }));
        service.Set("SetNavigationGamepad", DynValue.NewCallback((_, args) =>
        {
            var i = GetServiceMethodArgumentIndex(service, args);
            if (args.Count != i + 2 || !ReadGamepadType(args[i], out var type) || type != "Gamepad1" || args[i + 1].Type != DataType.Boolean)
                throw new ScriptRuntimeException("SetNavigationGamepad expects Gamepad1 and a boolean enabled value.");
            localNavigationGamepadEnabled = args[i + 1].Boolean;
            if (!localNavigationGamepadEnabled) CancelLocalSelectedActivationsForDevice("Gamepad1");
            return DynValue.Nil;
        }));
        service.Set("GetNavigationGamepads", DynValue.NewCallback((_, args) =>
        {
            RequireNoInputArguments(service, args);
            var result = new Table(script);
            if (gamepadAvailable && localNavigationGamepadEnabled) result.Set(1, DynValue.NewString("Gamepad1"));
            return DynValue.NewTable(result);
        }));
        service.Set("GetGamepadConnected", DynValue.NewCallback((_, args) =>
        {
            var i = GetServiceMethodArgumentIndex(service, args);
            if (args.Count != i + 1 || !ReadGamepadType(args[i], out var type)) throw new ScriptRuntimeException("GetGamepadConnected expects a gamepad input type.");
            return DynValue.NewBoolean(type == "Gamepad1" && gamepadAvailable);
        }));
        service.Set("IsGamepadButtonDown", DynValue.NewCallback((_, args) =>
        {
            var i = GetServiceMethodArgumentIndex(service, args);
            if (args.Count != i + 2 || !ReadGamepadType(args[i], out var type) || args[i + 1].Type != DataType.String)
                throw new ScriptRuntimeException("IsGamepadButtonDown expects a gamepad input type and key code.");
            return DynValue.NewBoolean(type == "Gamepad1" && gamepadAvailable && pressedInputTypes.GetValueOrDefault(args[i + 1].String) == "Gamepad1");
        }));
    }

    private static bool ReadGamepadType(DynValue value, out string type)
    {
        type = value.Type == DataType.String ? value.String : string.Empty;
        return type.Length == 8 && type.StartsWith("Gamepad", StringComparison.Ordinal) && type[7] is >= '1' and <= '8';
    }

    private void RequireNoInputArguments(Table service, CallbackArguments args)
    {
        if (args.Count != GetServiceMethodArgumentIndex(service, args)) throw new ScriptRuntimeException("This input query expects no arguments.");
    }

    private void RecordLastInputType(string type)
    {
        UpdateLocalPreferredInputFromActivity(type);
        if (lastInputType == type) return;
        var prompts = CaptureLocalInputPrompts();
        lastInputType = type;
        NotifyLocalInputPromptChanges(prompts);
        QueueUserInputListeners("LastInputTypeChanged", [DynValue.NewString(type)]);
    }

    private void UpdateLocalGamepadAvailability(bool available)
    {
        if (!available) localGamepadSupportedKeys.Clear();
        if (gamepadAvailable == available) return;
        gamepadAvailable = available;
        NotifyLocalInputCapabilityProperty("GamepadEnabled");
        if (!available) SetLocalPreferredInput("KeyboardAndMouse");
        if (!available) ClearLocalGamepadSample();
        if (!available)
            foreach (var key in pressedInputTypes.Where(pair => pair.Value == "Gamepad1").Select(pair => pair.Key).ToArray())
                FireUserInput(key, false, false, inputType: "Gamepad1");
        QueueUserInputListeners(available ? "GamepadConnected" : "GamepadDisconnected", [DynValue.NewString("Gamepad1")]);
    }

    private void ClearLocalInputDeviceState()
    {
        ResetLocalMouseIcon();
        ClearLocalGamepadSample();
        pressedInputTypes.Clear();
        pressedMouseButtons.Clear();
        lastInputType = "None";
        localPreferredInput = "KeyboardAndMouse";
        localMouseBehavior = "Default";
        localMouseDeltaSensitivity = 1;
        mouseDelta = [0, 0];
        localNavigationGamepadEnabled = true;
    }
}

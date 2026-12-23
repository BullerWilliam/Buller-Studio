using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private readonly LocalGamepadHaptics? hapticOutput;

    private Table CreateLocalHapticService()
    {
        var service = new Table(script);
        runtimeTypeTags.Add(service, new LuaXTypeTag("HapticService"));
        service.Set("Name", DynValue.NewString("HapticService"));
        service.Set("ClassName", DynValue.NewString("HapticService"));
        service.Set("IsA", DynValue.NewCallback((_, args) =>
        {
            var i = GetServiceMethodArgumentIndex(service, args);
            return DynValue.NewBoolean(args.Count == i + 1 && args[i].Type == DataType.String && args[i].String is "Object" or "Instance" or "HapticService");
        }));
        service.Set("IsVibrationSupported", DynValue.NewCallback((_, args) =>
        {
            RequireHapticClient();
            var i = GetServiceMethodArgumentIndex(service, args);
            if (args.Count != i + 1 || args[i].Type != DataType.String) throw new ScriptRuntimeException("IsVibrationSupported expects an input type.");
            return DynValue.NewBoolean(args[i].String == "Gamepad1" && hapticOutput is { } output &&
                (output.SupportsMotor("Large") || output.SupportsMotor("Small")));
        }));
        service.Set("IsMotorSupported", DynValue.NewCallback((_, args) =>
        {
            RequireHapticClient();
            var i = GetServiceMethodArgumentIndex(service, args);
            var (input, motor) = ReadHapticArguments(args, i, 2, false);
            return DynValue.NewBoolean(input == "Gamepad1" && hapticOutput?.SupportsMotor(motor) == true);
        }));
        service.Set("GetMotor", DynValue.NewCallback((_, args) =>
        {
            RequireHapticClient();
            var i = GetServiceMethodArgumentIndex(service, args);
            var (input, motor) = ReadHapticArguments(args, i, 2, false);
            return input == "Gamepad1" && hapticOutput?.GetMotor(motor) is { } value ? DynValue.NewNumber(value) : DynValue.Nil;
        }));
        service.Set("SetMotor", DynValue.NewCallback((_, args) =>
        {
            RequireHapticClient();
            var i = GetServiceMethodArgumentIndex(service, args);
            var (input, motor) = ReadHapticArguments(args, i, 3, true);
            if (args[i + 2].Type != DataType.Number || !double.IsFinite(args[i + 2].Number)) throw new ScriptRuntimeException("SetMotor expects a finite intensity.");
            if (!simulationPaused && input == "Gamepad1") hapticOutput?.TrySetMotor(motor, args[i + 2].Number);
            return DynValue.Nil;
        }));
        service.ReadOnly = true;
        return service;
    }

    private void RequireHapticClient()
    {
        if (currentGameScript is not { } owner || !IsClientScriptContext(FindScriptNode(owner.Id)))
            throw new ScriptRuntimeException("HapticService is only available to client scripts.");
    }

    private static (string Input, string Motor) ReadHapticArguments(CallbackArguments args, int i, int count, bool allowExtra)
    {
        if (args.Count < i + count || !allowExtra && args.Count != i + count
            || args[i].Type != DataType.String || args[i + 1].Type != DataType.String)
            throw new ScriptRuntimeException("Expected an input type and vibration motor.");
        var motor = args[i + 1].String;
        if (motor is not ("Large" or "Small" or "LeftTrigger" or "RightTrigger" or "LeftHand" or "RightHand"))
            throw new ScriptRuntimeException("Unknown vibration motor.");
        return (args[i].String, motor);
    }
}

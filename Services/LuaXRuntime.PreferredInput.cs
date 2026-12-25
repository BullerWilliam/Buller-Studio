using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private string localPreferredInput="KeyboardAndMouse";
    private static readonly string[] LocalInputCapabilityProperties=["PreferredInput","KeyboardEnabled","MouseEnabled","TouchEnabled","GamepadEnabled","MouseIconEnabled"];

    private void InstallPreferredInputEnum(Table enums)
    {
        var table=new Table(script);
        foreach(var name in new[]{"KeyboardAndMouse","Gamepad","Touch","MicroGamepad"}) table.Set(name,DynValue.NewString(name));
        table.ReadOnly=true;
        enums.Set("PreferredInput",DynValue.NewTable(table));
    }

    private void InstallLocalInputCapabilityProperties(Table service)
    {
        var signals=new Dictionary<string,Table>(StringComparer.Ordinal);
        foreach(var name in LocalInputCapabilityProperties) signals[name]=CreateUserInputSignal("PropertyChanged:"+name);
        service.Set("Changed",DynValue.NewTable(CreateUserInputSignal("CapabilityChanged")));
        service.Set("GetPropertyChangedSignal",DynValue.NewCallback((_,args)=>
        {
            var index=GetServiceMethodArgumentIndex(service,args);
            if(args.Count!=index+1 || args[index].Type!=DataType.String || !signals.TryGetValue(args[index].String,out var signal))
                throw new ScriptRuntimeException("Unknown local UserInputService capability property.");
            return DynValue.NewTable(signal);
        }));
        var meta=new Table(script);
        meta.Set("__index",DynValue.NewCallback((_,args)=>args.Count==2 && args[1].Type==DataType.String ? args[1].String switch
        {
            "PreferredInput"=>DynValue.NewString(localPreferredInput),
            "KeyboardEnabled" or "MouseEnabled"=>DynValue.True,
            "TouchEnabled"=>DynValue.False,
            "GamepadEnabled"=>DynValue.NewBoolean(gamepadAvailable),
            "MouseIconEnabled"=>DynValue.NewBoolean(localMouseIconEnabled),
            "MouseBehavior"=>DynValue.NewString(localMouseBehavior),
            "MouseDeltaSensitivity"=>DynValue.NewNumber(localMouseDeltaSensitivity),
            _=>DynValue.Nil
        }:DynValue.Nil));
        meta.Set("__newindex",DynValue.NewCallback((_,args)=>
        {
            if(args.Count!=3 || args[1].Type!=DataType.String) return DynValue.Nil;
            if(args[1].String=="MouseIconEnabled") return SetLocalMouseIconEnabled(args[2]);
            if(args[1].String=="MouseBehavior")
            {
                if(args[2].Type!=DataType.String || args[2].String is not ("Default" or "LockCenter" or "LockCurrentPosition"))
                    throw new ScriptRuntimeException("MouseBehavior must be Default, LockCenter, or LockCurrentPosition.");
                if(localMouseBehavior!=args[2].String) { localMouseBehavior=args[2].String; mouseDelta=[0,0]; }
                return DynValue.Nil;
            }
            if(args[1].String=="MouseDeltaSensitivity")
            {
                if(args[2].Type!=DataType.Number || !double.IsFinite(args[2].Number) || args[2].Number<0 || args[2].Number>10)
                    throw new ScriptRuntimeException("MouseDeltaSensitivity must be finite and between 0 and 10.");
                localMouseDeltaSensitivity=(float)args[2].Number;
                return DynValue.Nil;
            }
            if(LocalInputCapabilityProperties.Contains(args[1].String,StringComparer.Ordinal))
                throw new ScriptRuntimeException("UserInputService capability properties are read-only.");
            service.Set(args[1].String,args[2]);
            return DynValue.Nil;
        }));
        meta.ReadOnly=true;
        service.MetaTable=meta;
    }

    private void SetLocalPreferredInput(string type)
    {
        if(localPreferredInput==type) return;
        localPreferredInput=type;
        NotifyLocalInputCapabilityProperty("PreferredInput");
    }

    private void UpdateLocalPreferredInputFromActivity(string inputType)
    {
        if(inputType=="Gamepad1" && gamepadAvailable) SetLocalPreferredInput("Gamepad");
        else if(inputType=="Keyboard" || inputType=="MouseMovement" || IsMouseButtonType(inputType))
            SetLocalPreferredInput("KeyboardAndMouse");
    }

    private void NotifyLocalInputCapabilityProperty(string name)
    {
        QueueUserInputListeners("PropertyChanged:"+name, []);
        QueueUserInputListeners("CapabilityChanged", [DynValue.NewString(name)]);
    }
}

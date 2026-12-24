using System.Numerics;
using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private static readonly string[] LocalGamepadInputs = [..SceneNodeTypes.GamepadKeyCodes, "Thumbstick1", "Thumbstick2"];
    private readonly Dictionary<string,(Vector3 Position,Vector3 Delta,string State)> localGamepadSample = new(StringComparer.Ordinal);

    public void SetLocalGamepadSample(IEnumerable<string> down, float leftX, float leftY, float rightX, float rightY, float leftTrigger, float rightTrigger)
    {
        if(!gamepadAvailable || !float.IsFinite(leftX) || !float.IsFinite(leftY) || !float.IsFinite(rightX)
            || !float.IsFinite(rightY) || !float.IsFinite(leftTrigger) || !float.IsFinite(rightTrigger)) return;
        var pressed = down.ToHashSet(StringComparer.Ordinal);
        foreach(var code in LocalGamepadInputs)
        {
            var position=code switch
            {
                "Thumbstick1"=>new Vector3(Math.Clamp(leftX,-1,1),Math.Clamp(leftY,-1,1),0),
                "Thumbstick2"=>new Vector3(Math.Clamp(rightX,-1,1),Math.Clamp(rightY,-1,1),0),
                "ButtonL2"=>new Vector3(0,0,Math.Clamp(leftTrigger,0,1)),
                "ButtonR2"=>new Vector3(0,0,Math.Clamp(rightTrigger,0,1)),
                _=>new Vector3(0,0,pressed.Contains(code)?1:0)
            };
            var previous=localGamepadSample.GetValueOrDefault(code,(Vector3.Zero,Vector3.Zero,"End"));
            var state=position==Vector3.Zero ? "End" : previous.Item1==Vector3.Zero ? "Begin" : position!=previous.Item1 ? "Change" : previous.Item3;
            localGamepadSample[code]=(position,position-previous.Item1,state);
        }
    }

    private DynValue GetLocalGamepadState(Table service, CallbackArguments args)
    {
        var index=GetServiceMethodArgumentIndex(service,args);
        if(args.Count!=index+1 || !ReadGamepadType(args[index],out var type))
            throw new ScriptRuntimeException("GetGamepadState expects a gamepad input type.");
        var result=new Table(script);
        if(type!="Gamepad1" || !gamepadAvailable) return DynValue.NewTable(result);
        var n=0;
        foreach(var code in LocalGamepadInputs)
        {
            var sample=localGamepadSample.GetValueOrDefault(code,(Vector3.Zero,Vector3.Zero,"End"));
            result.Set(++n,DynValue.NewTable(CreateInputObject(code,sample.Item3,"Gamepad1",
                [sample.Item1.X,sample.Item1.Y,sample.Item1.Z],[sample.Item2.X,sample.Item2.Y,sample.Item2.Z])));
        }
        return DynValue.NewTable(result);
    }

    private void ClearLocalGamepadSample()=>localGamepadSample.Clear();
}

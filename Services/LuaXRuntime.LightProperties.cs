using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private static bool IsLocalLightProperty(SceneNode node,string name) =>
        SceneNodeTypes.IsLight(node) && (name.ToLowerInvariant() is "brightness" or "range" or "color" or "enabled"
        || node.Type is ("SpotLight" or "SurfaceLight") && name.ToLowerInvariant() is "angle" or "face");

    private DynValue GetLocalLightProperty(SceneNode node,string name) => name.ToLowerInvariant() switch
    {
        "brightness"=>DynValue.NewNumber(node.Brightness), "range"=>DynValue.NewNumber(node.Range),
        "angle"=>DynValue.NewNumber(node.Angle), "face"=>DynValue.NewString(node.Face),
        "color"=>ColorValue(node.Color), "enabled"=>DynValue.NewBoolean(node.Enabled), _=>DynValue.Nil
    };

    private DynValue SetLocalLightProperty(SceneNode node,string name,DynValue value)
    {
        if(!instances.TryGetValue(node.Id,out var instance)||!IsLiveInstance(node,instance))
            throw new ScriptRuntimeException("Light is not live.");
        string canonical;
        switch(name.ToLowerInvariant())
        {
            case "brightness": case "range": case "angle":
                if(value.Type!=DataType.Number||!double.IsFinite(value.Number))throw new ScriptRuntimeException("Light property requires a finite number.");
                canonical=name.ToLowerInvariant() switch{"brightness"=>"Brightness","range"=>"Range",_=>"Angle"};
                var next=canonical switch{"Brightness"=>(float)Math.Clamp(value.Number,0,8),"Range"=>(float)Math.Clamp(value.Number,1,1000),_=>(float)Math.Clamp(value.Number,1,175)};
                if(canonical=="Brightness"){if(node.Brightness==next)return DynValue.Nil;node.Brightness=next;}
                else if(canonical=="Range"){if(node.Range==next)return DynValue.Nil;node.Range=next;}
                else {if(node.Angle==next)return DynValue.Nil;node.Angle=next;}
                break;
            case "color":
                canonical="Color";
                if(!TryReadContrastColor(value,out _))throw new ScriptRuntimeException("Light.Color requires finite Color3.");
                var color=ReadColor(value,node.Color);if(color==node.Color)return DynValue.Nil;node.Color=color;break;
            case "face":
                canonical="Face";
                if(value.Type!=DataType.String||!SceneNodeTypes.IsFace(value.String))throw new ScriptRuntimeException("Light.Face requires NormalId.");
                if(node.Face==value.String)return DynValue.Nil;node.Face=value.String;break;
            case "enabled":
                canonical="Enabled";
                if(value.Type!=DataType.Boolean)throw new ScriptRuntimeException("Light.Enabled requires boolean.");
                if(node.Enabled==value.Boolean)return DynValue.Nil;node.Enabled=value.Boolean;break;
            default: throw new ScriptRuntimeException("Invalid Light property.");
        }
        NotifyPropertyChanged(node,canonical,GetLocalLightProperty(node,canonical));
        return DynValue.Nil;
    }
}

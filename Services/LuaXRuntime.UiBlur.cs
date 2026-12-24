using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private static bool IsLocalUiBlurMember(SceneNode node,string name)=>node.Type=="UIBlur"&&name.ToLowerInvariant() is ("strength" or "color" or "transparency" or "enabled");
    private DynValue GetLocalUiBlur(SceneNode node,string name)=>name.ToLowerInvariant() switch
    {
        "strength"=>DynValue.NewString(node.UiBlurStrength),
        "color"=>ColorValue(node.Color),
        "transparency"=>DynValue.NewNumber(node.Transparency),
        _=>DynValue.NewBoolean(node.Enabled)
    };
    private DynValue SetLocalUiBlur(SceneNode node,string name,DynValue value)
    {
        if(!instances.ContainsKey(node.Id))throw new ScriptRuntimeException("UIBlur is no longer live.");
        switch(name.ToLowerInvariant())
        {
            case "strength":
                if(value.Type!=DataType.String||!LocalUiBlur.ValidStrength(value.String))throw new ScriptRuntimeException("Invalid UIBlur Strength.");
                if(node.UiBlurStrength==value.String)return DynValue.Nil;
                node.UiBlurStrength=value.String;name="Strength";break;
            case "color":
                if(!IsTypedValue(value,"Color3"))throw new ScriptRuntimeException("UIBlur Color requires Color3.");
                var color=ReadColor(value,node.Color);
                if(node.Color==color)return DynValue.Nil;
                node.Color=color;name="Color";break;
            case "transparency":
                if(value.Type!=DataType.Number||!double.IsFinite(value.Number))throw new ScriptRuntimeException("UIBlur Transparency requires a finite number.");
                var transparency=(float)Math.Clamp(value.Number,0,1);
                if(node.Transparency==transparency)return DynValue.Nil;
                node.Transparency=transparency;name="Transparency";break;
            default:
                if(value.Type!=DataType.Boolean)throw new ScriptRuntimeException("UIBlur Enabled requires a boolean.");
                if(node.Enabled==value.Boolean)return DynValue.Nil;
                node.Enabled=value.Boolean;name="Enabled";break;
        }
        NotifyPropertyChanged(node,name,GetLocalUiBlur(node,name));return DynValue.Nil;
    }
}

using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private static bool IsLocalCanvasGroupTintMember(SceneNode node,string name)=>node.Type is ("CanvasGroup" or "UICanvasGroup")&&
        (name.Equals("GroupColor3",StringComparison.OrdinalIgnoreCase)||name.Equals("GroupTransparency",StringComparison.OrdinalIgnoreCase));

    private DynValue GetLocalCanvasGroupTint(SceneNode node,string name)=>name.Equals("GroupColor3",StringComparison.OrdinalIgnoreCase)
        ?TextColorValue(node.GroupColor3):DynValue.NewNumber(node.GroupTransparency);

    private DynValue SetLocalCanvasGroupTint(SceneNode node,string name,DynValue value)
    {
        if(!instances.ContainsKey(node.Id))throw new ScriptRuntimeException("CanvasGroup is no longer live.");
        if(name.Equals("GroupColor3",StringComparison.OrdinalIgnoreCase))
        {
            if(!TryReadContrastColor(value,out _))throw new ScriptRuntimeException("GroupColor3 requires a finite Color3.");
            var color=ReadColor(value,node.GroupColor3);
            if(string.Equals(node.GroupColor3,color,StringComparison.OrdinalIgnoreCase))return DynValue.Nil;
            node.GroupColor3=color;
            NotifyPropertyChanged(node,"GroupColor3",TextColorValue(color));
        }
        else
        {
            if(value.Type!=DataType.Number||!double.IsFinite(value.Number))throw new ScriptRuntimeException("GroupTransparency requires a finite number.");
            var transparency=(float)Math.Clamp(value.Number,0,1);
            if(node.GroupTransparency==transparency)return DynValue.Nil;
            node.GroupTransparency=transparency;
            NotifyPropertyChanged(node,"GroupTransparency",DynValue.NewNumber(transparency));
        }
        return DynValue.Nil;
    }
}

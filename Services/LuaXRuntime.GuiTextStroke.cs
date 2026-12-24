using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private static bool IsLocalTextStrokeMember(SceneNode node,string name)=>node.Type is ("TextLabel" or "TextButton" or "TextBox")
        && (name.Equals("TextStrokeColor3",StringComparison.OrdinalIgnoreCase)||name.Equals("TextStrokeTransparency",StringComparison.OrdinalIgnoreCase));

    private DynValue GetLocalTextStroke(SceneNode node,string name)=>name.Equals("TextStrokeColor3",StringComparison.OrdinalIgnoreCase)
        ?TextColorValue(node.GuiTextStrokeColor3):DynValue.NewNumber(node.GuiTextStrokeTransparency);

    private DynValue SetLocalTextStroke(SceneNode node,string name,DynValue value)
    {
        if(!instances.ContainsKey(node.Id))throw new ScriptRuntimeException("Text GUI object is no longer live.");
        if(name.Equals("TextStrokeColor3",StringComparison.OrdinalIgnoreCase))
        {
            if(!TryReadContrastColor(value,out _))throw new ScriptRuntimeException("TextStrokeColor3 requires a finite Color3.");
            var color=ReadColor(value,node.GuiTextStrokeColor3);
            if(string.Equals(node.GuiTextStrokeColor3,color,StringComparison.OrdinalIgnoreCase))return DynValue.Nil;
            node.GuiTextStrokeColor3=color;
            NotifyPropertyChanged(node,"TextStrokeColor3",TextColorValue(color));
        }
        else
        {
            if(value.Type!=DataType.Number||!double.IsFinite(value.Number))throw new ScriptRuntimeException("TextStrokeTransparency requires a finite number.");
            var transparency=(float)Math.Clamp(value.Number,0,1);
            if(node.GuiTextStrokeTransparency==transparency)return DynValue.Nil;
            node.GuiTextStrokeTransparency=transparency;
            NotifyPropertyChanged(node,"TextStrokeTransparency",DynValue.NewNumber(transparency));
        }
        return DynValue.Nil;
    }
}

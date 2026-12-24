using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private static bool IsLocalGuiDragDirectionMember(SceneNode node,string name)=>node.Type=="UIDragDetector"
        && (name.Equals("DragStyle",StringComparison.OrdinalIgnoreCase)||name.Equals("DragAxis",StringComparison.OrdinalIgnoreCase));

    private DynValue GetLocalGuiDragDirection(SceneNode node,string name)=>name.Equals("DragStyle",StringComparison.OrdinalIgnoreCase)
        ?DynValue.NewString(node.GuiDragStyle):Vector2Value(node.GuiDragAxis);

    private DynValue SetLocalGuiDragDirection(SceneNode node,string name,DynValue value)
    {
        if(!instances.ContainsKey(node.Id))throw new ScriptRuntimeException("UIDragDetector is no longer live.");
        if(name.Equals("DragStyle",StringComparison.OrdinalIgnoreCase))
        {
            if(value.Type!=DataType.String||value.String is not ("TranslateLine" or "TranslatePlane"))
                throw new ScriptRuntimeException("Unsupported local UIDragDetector DragStyle.");
            if(node.GuiDragStyle==value.String)return DynValue.Nil;
            node.GuiDragStyle=value.String;
            NotifyPropertyChanged(node,"DragStyle",value);
        }
        else
        {
            if(!TryReadVector2(value,out var axis)||!LocalGuiDragProjection.ValidAxis(axis))
                throw new ScriptRuntimeException("DragAxis requires a finite nonzero Vector2.");
            if(node.GuiDragAxis.SequenceEqual(axis))return DynValue.Nil;
            node.GuiDragAxis=axis;
            NotifyPropertyChanged(node,"DragAxis",Vector2Value(axis));
        }
        return DynValue.Nil;
    }

    private void InstallLocalGuiDragStyleEnum(Table enums)
    {
        var styles=new Table(script);
        foreach(var style in new[]{"TranslateLine","TranslatePlane"})styles.Set(style,DynValue.NewString(style));
        styles.ReadOnly=true;
        enums.Set("UIDragDetectorDragStyle",DynValue.NewTable(styles));
    }
}

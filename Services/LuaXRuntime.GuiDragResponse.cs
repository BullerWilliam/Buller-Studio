using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private readonly HashSet<string> localActiveGuiDragIds=new(StringComparer.Ordinal);

    private static bool IsLocalGuiDragResponseMember(SceneNode node,string name)=>node.Type=="UIDragDetector"&&
        (name.Equals("ResponseStyle",StringComparison.OrdinalIgnoreCase)||name.Equals("DragUDim2",StringComparison.OrdinalIgnoreCase));

    private DynValue GetLocalGuiDragResponse(SceneNode node,string name)=>name.Equals("ResponseStyle",StringComparison.OrdinalIgnoreCase)
        ?DynValue.NewString(node.GuiDragResponseStyle):CreateUDim2Value(node.GuiDragTranslationScale,node.GuiDragTranslationOffset);

    private DynValue SetLocalGuiDragResponse(SceneNode node,string name,DynValue value)
    {
        if(!instances.ContainsKey(node.Id))throw new ScriptRuntimeException("UIDragDetector is no longer live.");
        if(name.Equals("ResponseStyle",StringComparison.OrdinalIgnoreCase))
        {
            if(value.Type!=DataType.String||!LocalGuiDragResponse.ValidStyle(value.String))throw new ScriptRuntimeException("Invalid UIDragDetector ResponseStyle.");
            if(node.GuiDragResponseStyle==value.String)return DynValue.Nil;
            node.GuiDragResponseStyle=value.String;
            NotifyPropertyChanged(node,"ResponseStyle",value);
            return DynValue.Nil;
        }
        if(localActiveGuiDragIds.Contains(node.Id))throw new ScriptRuntimeException("DragUDim2 cannot be set during an active drag.");
        if(!IsTypedValue(value,"UDim2")||!TryReadUDim2(value,out var scale,out var offset))throw new ScriptRuntimeException("DragUDim2 requires a finite UDim2.");
        if(node.GuiDragTranslationScale.SequenceEqual(scale)&&node.GuiDragTranslationOffset.SequenceEqual(offset))return DynValue.Nil;
        SceneNode? changedParent=null;
        if(LocalGuiDragResponse.MovesParent(node.GuiDragResponseStyle)&&FindParentNode(node) is { } parent&&IsGuiObject(parent))
        {
            if(!LocalGuiDragResponse.TryMoveParent(parent,parent.PositionScale,parent.Position,node.GuiDragTranslationScale,node.GuiDragTranslationOffset,scale,offset))
                throw new ScriptRuntimeException("Drag translation would exceed the local position range.");
            changedParent=parent;
        }
        node.GuiDragTranslationScale=scale;
        node.GuiDragTranslationOffset=offset;
        if(changedParent is not null&&instances.TryGetValue(changedParent.Id,out var parentInstance))
        {
            WriteInstanceProperty(changedParent,parentInstance,"position");
            NotifyPropertyChanged(changedParent,"Position",GetPropertyValue(changedParent,"Position"));
        }
        NotifyPropertyChanged(node,"DragUDim2",GetLocalGuiDragResponse(node,"DragUDim2"));
        return DynValue.Nil;
    }

    private void InstallLocalGuiDragResponseEnum(Table enums)
    {
        var styles=new Table(script);
        foreach(var style in new[]{"Offset","Scale","CustomOffset","CustomScale"})styles.Set(style,DynValue.NewString(style));
        styles.ReadOnly=true;
        enums.Set("UIDragDetectorResponseStyle",DynValue.NewTable(styles));
    }
}

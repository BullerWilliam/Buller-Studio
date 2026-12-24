using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private static bool IsScrollBarTransparencyMember(SceneNode node,string name)=>node.Type=="ScrollingFrame" && name.Equals("ScrollBarImageTransparency",StringComparison.OrdinalIgnoreCase);

    private DynValue SetScrollBarTransparency(SceneNode node,DynValue value)
    {
        if(!instances.ContainsKey(node.Id))throw new ScriptRuntimeException("ScrollingFrame is no longer live.");
        if(value.Type!=DataType.Number||!double.IsFinite(value.Number))throw new ScriptRuntimeException("ScrollBarImageTransparency requires a finite number.");
        var transparency=(float)Math.Clamp(value.Number,0,1);
        if(node.ScrollBarImageTransparency==transparency)return DynValue.Nil;
        node.ScrollBarImageTransparency=transparency;
        NotifyPropertyChanged(node,"ScrollBarImageTransparency",DynValue.NewNumber(transparency));
        return DynValue.Nil;
    }
}

using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private static bool IsScrollBarColorMember(SceneNode node,string name)=>node.Type=="ScrollingFrame"&&name.Equals("ScrollBarImageColor3",StringComparison.OrdinalIgnoreCase);

    private DynValue SetScrollBarColor(SceneNode node,DynValue value)
    {
        if(!instances.ContainsKey(node.Id))throw new ScriptRuntimeException("ScrollingFrame is no longer live.");
        if(!TryReadContrastColor(value,out _))throw new ScriptRuntimeException("ScrollBarImageColor3 requires a finite Color3.");
        var color=ReadColor(value,node.ScrollBarImageColor3);
        if(string.Equals(node.ScrollBarImageColor3,color,StringComparison.OrdinalIgnoreCase))return DynValue.Nil;
        node.ScrollBarImageColor3=color;
        NotifyPropertyChanged(node,"ScrollBarImageColor3",TextColorValue(color));
        return DynValue.Nil;
    }
}

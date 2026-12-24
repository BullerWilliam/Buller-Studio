using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private static bool IsLocalPlaceholderColorMember(SceneNode node,string name)=>node.Type=="TextBox" && name.Equals("PlaceholderColor3",StringComparison.OrdinalIgnoreCase);

    private DynValue SetLocalPlaceholderColor(SceneNode node,DynValue value)
    {
        if(!instances.ContainsKey(node.Id))throw new ScriptRuntimeException("TextBox is no longer live.");
        if(!TryReadContrastColor(value,out _))throw new ScriptRuntimeException("PlaceholderColor3 requires a finite Color3.");
        var color=ReadColor(value,node.PlaceholderColor3);
        if(string.Equals(node.PlaceholderColor3,color,StringComparison.OrdinalIgnoreCase))return DynValue.Nil;
        node.PlaceholderColor3=color;
        NotifyPropertyChanged(node,"PlaceholderColor3",TextColorValue(color));
        return DynValue.Nil;
    }
}

using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private static bool IsLocalVisibleGraphemesMember(SceneNode node,string name)=>node.Type is ("TextLabel" or "TextButton" or "TextBox")&&name.Equals("MaxVisibleGraphemes",StringComparison.OrdinalIgnoreCase);

    private DynValue SetLocalVisibleGraphemes(SceneNode node,DynValue value)
    {
        if(!instances.ContainsKey(node.Id))throw new ScriptRuntimeException("Text GUI object is no longer live.");
        if(value.Type!=DataType.Number||!double.IsFinite(value.Number)||value.Number!=Math.Truncate(value.Number)
            ||value.Number< -1||value.Number>int.MaxValue)throw new ScriptRuntimeException("MaxVisibleGraphemes requires an integer from -1 to 2147483647.");
        var limit=(int)value.Number;
        if(node.MaxVisibleGraphemes==limit)return DynValue.Nil;
        node.MaxVisibleGraphemes=limit;
        NotifyPropertyChanged(node,"MaxVisibleGraphemes",value);
        return DynValue.Nil;
    }
}

using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private static bool IsLocalListWrapMember(SceneNode node,string name)=>node.Type=="UIListLayout" && name.Equals("Wraps",StringComparison.OrdinalIgnoreCase);

    private DynValue SetLocalListWrap(SceneNode node,DynValue value)
    {
        if(!instances.ContainsKey(node.Id))throw new ScriptRuntimeException("UIListLayout is no longer live.");
        if(value.Type!=DataType.Boolean)throw new ScriptRuntimeException("Wraps requires a boolean.");
        if(node.ListWraps==value.Boolean)return DynValue.Nil;
        node.ListWraps=value.Boolean;
        NotifyPropertyChanged(node,"Wraps",DynValue.NewBoolean(node.ListWraps));
        return DynValue.Nil;
    }
}

using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private static bool IsTextBoxWrapMember(SceneNode node,string name)=>node.Type=="TextBox" && name.Equals("TextWrapped",StringComparison.OrdinalIgnoreCase);

    private DynValue SetTextBoxWrap(SceneNode node,DynValue value)
    {
        if(!instances.ContainsKey(node.Id))throw new ScriptRuntimeException("TextBox is no longer live.");
        if(value.Type!=DataType.Boolean)throw new ScriptRuntimeException("TextWrapped requires a boolean.");
        if(node.TextWrapped==value.Boolean)return DynValue.Nil;
        node.TextWrapped=value.Boolean;
        NotifyPropertyChanged(node,"TextWrapped",DynValue.NewBoolean(node.TextWrapped));
        return DynValue.Nil;
    }
}

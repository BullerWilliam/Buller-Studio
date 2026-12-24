using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private static bool IsLocalTextLineHeightMember(SceneNode node,string name)=>node.Type is ("TextLabel" or "TextButton") && name.Equals("LineHeight",StringComparison.OrdinalIgnoreCase);

    private DynValue SetLocalTextLineHeight(SceneNode node,DynValue value)
    {
        if(!instances.ContainsKey(node.Id))throw new ScriptRuntimeException("Text GUI object is no longer live.");
        if(value.Type!=DataType.Number||!double.IsFinite(value.Number))throw new ScriptRuntimeException("LineHeight requires a finite number.");
        var multiplier=(float)Math.Clamp(value.Number,1,3);
        if(node.TextLineHeight==multiplier)return DynValue.Nil;
        node.TextLineHeight=multiplier;
        NotifyPropertyChanged(node,"LineHeight",DynValue.NewNumber(multiplier));
        return DynValue.Nil;
    }
}

using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private static bool IsLocalTextTruncateMember(SceneNode node,string name)=>node.Type is ("TextLabel" or "TextButton") && name.Equals("TextTruncate",StringComparison.OrdinalIgnoreCase);

    private DynValue SetLocalTextTruncate(SceneNode node,DynValue value)
    {
        if(!instances.ContainsKey(node.Id))throw new ScriptRuntimeException("Text GUI object is no longer live.");
        if(value.Type!=DataType.String||value.String is not ("None" or "AtEnd" or "SplitWord"))throw new ScriptRuntimeException("Invalid TextTruncate.");
        if(node.TextTruncate==value.String)return DynValue.Nil;
        node.TextTruncate=value.String;
        NotifyPropertyChanged(node,"TextTruncate",value);
        return DynValue.Nil;
    }

    private void InstallLocalTextTruncateEnum(Table enums)
    {
        var items=new Table(script);
        foreach(var item in new[]{"None","AtEnd","SplitWord"})items.Set(item,DynValue.NewString(item));
        items.ReadOnly=true;
        enums.Set("TextTruncate",DynValue.NewTable(items));
    }
}

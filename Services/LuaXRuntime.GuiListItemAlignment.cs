using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private static bool IsLocalListItemAlignmentMember(SceneNode node,string name)=>node.Type=="UIListLayout" && name.Equals("ItemLineAlignment",StringComparison.OrdinalIgnoreCase);

    private DynValue SetLocalListItemAlignment(SceneNode node,DynValue value)
    {
        if(!instances.ContainsKey(node.Id))throw new ScriptRuntimeException("UIListLayout is no longer live.");
        if(value.Type!=DataType.String||!LocalListItemAlignment.IsValid(value.String))throw new ScriptRuntimeException("Invalid ItemLineAlignment.");
        if(node.ItemLineAlignment==value.String)return DynValue.Nil;
        node.ItemLineAlignment=value.String;
        NotifyPropertyChanged(node,"ItemLineAlignment",value);
        return DynValue.Nil;
    }

    private void InstallLocalListItemAlignmentEnum(Table enums)
    {
        var items=new Table(script);
        foreach(var item in new[]{"Automatic","Start","Center","End","Stretch"})items.Set(item,DynValue.NewString(item));
        items.ReadOnly=true;
        enums.Set("ItemLineAlignment",DynValue.NewTable(items));
    }
}

using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private static bool IsLocalTextDirectionMember(SceneNode node,string name)=>node.Type is ("TextLabel" or "TextButton" or "TextBox") && name.Equals("TextDirection",StringComparison.OrdinalIgnoreCase);

    private DynValue SetLocalTextDirection(SceneNode node,DynValue value)
    {
        if(!instances.ContainsKey(node.Id))throw new ScriptRuntimeException("Text GUI object is no longer live.");
        if(value.Type!=DataType.String||value.String is not ("Auto" or "LeftToRight" or "RightToLeft"))throw new ScriptRuntimeException("Invalid TextDirection.");
        if(node.GuiTextDirection==value.String)return DynValue.Nil;
        node.GuiTextDirection=value.String;
        NotifyPropertyChanged(node,"TextDirection",value);
        return DynValue.Nil;
    }

    private void InstallLocalTextDirectionEnum(Table enums)
    {
        var items=new Table(script);
        foreach(var item in new[]{"Auto","LeftToRight","RightToLeft"})items.Set(item,DynValue.NewString(item));
        items.ReadOnly=true;
        enums.Set("TextDirection",DynValue.NewTable(items));
    }
}

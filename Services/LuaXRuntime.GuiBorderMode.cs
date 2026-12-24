using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private static bool IsLocalGuiBorderModeMember(SceneNode node,string name)=>IsLocalGuiGeometryType(node)&&node.Type!="ScreenGui"&&name.Equals("BorderMode",StringComparison.OrdinalIgnoreCase);

    private DynValue SetLocalGuiBorderMode(SceneNode node,DynValue value)
    {
        if(!instances.ContainsKey(node.Id))throw new ScriptRuntimeException("GUI object is no longer live.");
        if(value.Type!=DataType.String||value.String is not ("Outline" or "Middle" or "Inset"))throw new ScriptRuntimeException("Invalid BorderMode.");
        if(node.GuiBorderMode==value.String)return DynValue.Nil;
        node.GuiBorderMode=value.String;
        NotifyPropertyChanged(node,"BorderMode",value);
        return DynValue.Nil;
    }

    private void InstallLocalGuiBorderModeEnum(Table enums)
    {
        var items=new Table(script);
        foreach(var item in new[]{"Outline","Middle","Inset"})items.Set(item,DynValue.NewString(item));
        items.ReadOnly=true;
        enums.Set("BorderMode",DynValue.NewTable(items));
    }
}

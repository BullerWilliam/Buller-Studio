using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private static bool IsLocalListFlexMember(SceneNode node,string name)=>node.Type=="UIListLayout"
        &&(name.Equals("HorizontalFlex",StringComparison.OrdinalIgnoreCase)||name.Equals("VerticalFlex",StringComparison.OrdinalIgnoreCase));

    private DynValue GetLocalListFlex(SceneNode node,string name)=>DynValue.NewString(name.Equals("HorizontalFlex",StringComparison.OrdinalIgnoreCase)?node.HorizontalFlex:node.VerticalFlex);

    private DynValue SetLocalListFlex(SceneNode node,string name,DynValue value)
    {
        if(!instances.ContainsKey(node.Id))throw new ScriptRuntimeException("UIListLayout is no longer live.");
        if(value.Type!=DataType.String||!LocalListFlexDistribution.IsValid(value.String))throw new ScriptRuntimeException("Invalid UIFlexAlignment.");
        var horizontal=name.Equals("HorizontalFlex",StringComparison.OrdinalIgnoreCase);
        var property=horizontal?"HorizontalFlex":"VerticalFlex";
        if(GetLocalListFlex(node,property).String==value.String)return DynValue.Nil;
        if(horizontal)node.HorizontalFlex=value.String;else node.VerticalFlex=value.String;
        NotifyPropertyChanged(node,property,value);
        return DynValue.Nil;
    }

    private void InstallLocalListFlexAlignmentEnum(Table enums)
    {
        var items=new Table(script);
        foreach(var item in new[]{"None","Fill","SpaceAround","SpaceBetween","SpaceEvenly"})items.Set(item,DynValue.NewString(item));
        items.ReadOnly=true;
        enums.Set("UIFlexAlignment",DynValue.NewTable(items));
    }
}

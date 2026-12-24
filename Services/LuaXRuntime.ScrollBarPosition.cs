using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private static bool IsScrollBarPositionMember(SceneNode node,string name)=>node.Type=="ScrollingFrame"&&name.Equals("VerticalScrollBarPosition",StringComparison.OrdinalIgnoreCase);

    private DynValue SetScrollBarPosition(SceneNode node,DynValue value)
    {
        if(!instances.ContainsKey(node.Id))throw new ScriptRuntimeException("ScrollingFrame is no longer live.");
        if(value.Type!=DataType.String||value.String is not ("Left" or "Right"))throw new ScriptRuntimeException("Invalid VerticalScrollBarPosition.");
        if(node.VerticalScrollBarPosition==value.String)return DynValue.Nil;
        node.VerticalScrollBarPosition=value.String;
        NotifyPropertyChanged(node,"VerticalScrollBarPosition",value);
        return DynValue.Nil;
    }

    private void InstallLocalScrollBarPositionEnum(Table enums)
    {
        var items=new Table(script);
        foreach(var item in new[]{"Right","Left"})items.Set(item,DynValue.NewString(item));
        items.ReadOnly=true;
        enums.Set("VerticalScrollBarPosition",DynValue.NewTable(items));
    }
}

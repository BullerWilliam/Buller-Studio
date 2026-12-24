using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private static bool IsLocalScrollInsetMember(SceneNode node,string name)=>node.Type=="ScrollingFrame"&&name.ToLowerInvariant() is ("verticalscrollbarinset" or "horizontalscrollbarinset");
    private DynValue GetLocalScrollInset(SceneNode node,string name)=>DynValue.NewString(name.Equals("VerticalScrollBarInset",StringComparison.OrdinalIgnoreCase)?node.VerticalScrollBarInset:node.HorizontalScrollBarInset);
    private DynValue SetLocalScrollInset(SceneNode node,string name,DynValue value)
    {
        if(!instances.ContainsKey(node.Id))throw new ScriptRuntimeException("ScrollingFrame is no longer live.");
        if(value.Type!=DataType.String||!LocalScrollInset.ValidMode(value.String))throw new ScriptRuntimeException("Invalid ScrollBarInset.");
        if(name.Equals("VerticalScrollBarInset",StringComparison.OrdinalIgnoreCase))
        {
            if(node.VerticalScrollBarInset==value.String)return DynValue.Nil;
            node.VerticalScrollBarInset=value.String;name="VerticalScrollBarInset";
        }
        else
        {
            if(node.HorizontalScrollBarInset==value.String)return DynValue.Nil;
            node.HorizontalScrollBarInset=value.String;name="HorizontalScrollBarInset";
        }
        NotifyPropertyChanged(node,name,value);
        return DynValue.Nil;
    }
    private void InstallLocalScrollInsetEnum(Table enums)
    {
        var modes=new Table(script);
        foreach(var mode in new[]{"None","ScrollBar","Always"})modes.Set(mode,DynValue.NewString(mode));
        modes.ReadOnly=true;enums.Set("ScrollBarInset",DynValue.NewTable(modes));
    }
}

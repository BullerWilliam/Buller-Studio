using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private static bool IsLocalPageWheelMember(SceneNode node,string name)=>node.Type=="UIPageLayout"&&name.Equals("ScrollWheelInputEnabled",StringComparison.OrdinalIgnoreCase);

    private DynValue SetLocalPageWheel(SceneNode node,DynValue value)
    {
        if(!instances.ContainsKey(node.Id))throw new ScriptRuntimeException("UIPageLayout is no longer live.");
        if(value.Type!=DataType.Boolean)throw new ScriptRuntimeException("ScrollWheelInputEnabled requires a boolean.");
        if(node.ScrollWheelInputEnabled==value.Boolean)return DynValue.Nil;
        node.ScrollWheelInputEnabled=value.Boolean;
        NotifyPropertyChanged(node,"ScrollWheelInputEnabled",value);
        return DynValue.Nil;
    }

    public bool TryNavigateLocalPageWheel(string layoutId,string parentId,int delta)
    {
        if(delta==0)return false;
        SynchronizeInstances();
        if(FindScriptNode(layoutId) is not {Type:"UIPageLayout",ScrollWheelInputEnabled:true} layout
            ||!instances.TryGetValue(layout.Id,out var instance)||!IsLiveInstance(layout,instance)||!IsAttached(layout)
            ||FindParentNode(layout) is not { } parent||parent.Id!=parentId||!parent.Visible)return false;
        var pages=GetPageNodes(layout);
        if(pages.Length==0)return false;
        var current=LocalPageLayout.NormalizeIndex(layout.CurrentPageIndex,pages.Length,layout.Circular);
        SelectPage(layout,pages,LocalPageLayout.NormalizeIndex(current+(delta>0?-1:1),pages.Length,layout.Circular));
        return true;
    }
}

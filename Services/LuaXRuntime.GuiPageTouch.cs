using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private static bool IsLocalPageTouchMember(SceneNode node,string name)=>node.Type=="UIPageLayout"&&name.ToLowerInvariant() is ("touchinputenabled" or "gamepadinputenabled" or "filldirection");
    private DynValue GetLocalPageTouch(SceneNode node,string name)=>name.Equals("FillDirection",StringComparison.OrdinalIgnoreCase)?DynValue.NewString(node.FillDirection):DynValue.NewBoolean(name.Equals("GamepadInputEnabled",StringComparison.OrdinalIgnoreCase)?node.GamepadInputEnabled:node.TouchInputEnabled);
    private DynValue SetLocalPageTouch(SceneNode node,string name,DynValue value)
    {
        if(!instances.ContainsKey(node.Id))throw new ScriptRuntimeException("UIPageLayout is no longer live.");
        if(name.Equals("FillDirection",StringComparison.OrdinalIgnoreCase))
        {
            if(value.Type!=DataType.String||value.String is not ("Horizontal" or "Vertical"))throw new ScriptRuntimeException("Invalid UIPageLayout FillDirection.");
            if(node.FillDirection==value.String)return DynValue.Nil;
            node.FillDirection=value.String;name="FillDirection";
        }
        else if(name.Equals("GamepadInputEnabled",StringComparison.OrdinalIgnoreCase))
        {
            if(value.Type!=DataType.Boolean)throw new ScriptRuntimeException("GamepadInputEnabled requires a boolean.");
            if(node.GamepadInputEnabled==value.Boolean)return DynValue.Nil;
            node.GamepadInputEnabled=value.Boolean;name="GamepadInputEnabled";
        }
        else
        {
            if(value.Type!=DataType.Boolean)throw new ScriptRuntimeException("TouchInputEnabled requires a boolean.");
            if(node.TouchInputEnabled==value.Boolean)return DynValue.Nil;
            node.TouchInputEnabled=value.Boolean;name="TouchInputEnabled";
        }
        NotifyPropertyChanged(node,name,value);
        return DynValue.Nil;
    }
    public bool TryNavigateLocalPageTouch(string layoutId,string parentId,string startPageId,double dx,double dy)
    {
        if(!double.IsFinite(dx)||!double.IsFinite(dy))return false;
        SynchronizeInstances();
        if(FindScriptNode(layoutId) is not {Type:"UIPageLayout",TouchInputEnabled:true} layout
            ||!instances.TryGetValue(layout.Id,out var instance)||!IsLiveInstance(layout,instance)||!IsAttached(layout)
            ||FindParentNode(layout) is not {} parent||parent.Id!=parentId||!parent.Visible)return false;
        var main=layout.FillDirection=="Vertical"?dy:dx;
        var cross=layout.FillDirection=="Vertical"?dx:dy;
        if(Math.Abs(main)<24||Math.Abs(main)<Math.Abs(cross)*1.25)return false;
        var pages=GetPageNodes(layout);
        if(pages.Length==0)return false;
        var current=LocalPageLayout.NormalizeIndex(layout.CurrentPageIndex,pages.Length,layout.Circular);
        if(pages[current-1].Id!=startPageId)return false;
        SelectPage(layout,pages,LocalPageLayout.NormalizeIndex(current+(main>0?-1:1),pages.Length,layout.Circular));
        return true;
    }
}

using BullerStudio.Models;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private (SceneNode Layout,SceneNode[] Pages,int Current,int Step,string Direction)? FindLocalPageGamepadTarget(SceneNode selected,string key)
    {
        if(key is not ("DPadUp" or "DPadDown" or "DPadLeft" or "DPadRight" or "ButtonL1" or "ButtonR1")||!IsRenderedLocalGui(selected))return null;
        for(var page=selected;FindParentNode(page) is {} parent;page=parent)
        {
            if(parent.Children.FirstOrDefault(child=>child.Type=="UIPageLayout") is not {GamepadInputEnabled:true} layout
                ||!instances.TryGetValue(layout.Id,out var instance)||!IsLiveInstance(layout,instance))continue;
            var vertical=layout.FillDirection=="Vertical";
            var step=key switch
            {
                "ButtonL1"=>-1,"ButtonR1"=>1,
                "DPadUp" when vertical=>-1,"DPadDown" when vertical=>1,
                "DPadLeft" when !vertical=>-1,"DPadRight" when !vertical=>1,_=>0
            };
            if(step==0)continue;
            var pages=GetPageNodes(layout);
            var current=LocalPageLayout.NormalizeIndex(layout.CurrentPageIndex,pages.Length,layout.Circular);
            if(current<1||!ReferenceEquals(pages[current-1],page))continue;
            return (layout,pages,current,step,vertical?(step<0?"Up":"Down"):(step<0?"Left":"Right"));
        }
        return null;
    }

    private bool TryNavigateLocalPageGamepad(SceneNode selected,string key)
    {
        if(FindLocalPageGamepadTarget(selected,key) is not {} target)return false;
        var index=LocalPageLayout.NormalizeIndex(target.Current+target.Step,target.Pages.Length,target.Layout.Circular);
        if(index==target.Current)return true;
        var nextPage=target.Pages[index-1];
        SelectPage(target.Layout,target.Pages,index);
        if(!ReferenceEquals(localSelectedGui,selected)||!ReferenceEquals(GetCurrentPage(target.Layout),nextPage))return true;
        var next=FirstLocalSelectable(LocalSelectionCandidates().Where(candidate=>ReferenceEquals(candidate.Node,nextPage)||IsBelowLocalSelectionParent(candidate.Node,nextPage)));
        SetLocalSelectedGui(next,target.Direction);
        return true;
    }
}

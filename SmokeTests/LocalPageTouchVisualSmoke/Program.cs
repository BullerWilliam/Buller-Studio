using BullerStudio.Models;
using BullerStudio.Services;
using System.Windows;
using System.Windows.Controls;

internal static class Program
{
    [STAThread]
    public static void Main()
    {
        var scene=new GameProject();
        var panel=new SceneNode {Type="Frame",Name="Panel",Size=[100,80,0],BorderSizePixel=0,ClipsDescendants=true};
        var layout=new SceneNode {Type="UIPageLayout",Name="Pages",CurrentPageIndex=1};
        var first=new SceneNode {Type="Frame",Name="First",LayoutOrder=1,Size=[80,60,0],BorderSizePixel=0};
        var second=new SceneNode {Type="Frame",Name="Second",LayoutOrder=2,Size=[80,60,0],BorderSizePixel=0};
        first.Children.Add(new SceneNode {Type="TextButton",Name="Button",Position=[5,5,0],Size=[30,20,0],BorderSizePixel=0});
        panel.Children.AddRange([layout,first,second]);
        var other=new SceneNode {Type="Frame",Name="Other",Position=[120,0,0],Size=[40,40,0],BorderSizePixel=0};
        scene.Gui.Children[0].Children.AddRange([panel,other]);
        Canvas Render()
        {
            var viewport=GuiRenderService.Render(scene,true,180,120,activated:_=>{});
            viewport.Measure(new Size(180,120));viewport.Arrange(new Rect(0,0,180,120));viewport.UpdateLayout();
            return viewport;
        }
        var view=Render();var point=new Point(50,40);var button=new Point(15,15);var outside=new Point(135,20);
        var source=view.InputHitTest(point) as DependencyObject;
        var buttonSource=view.InputHitTest(button) as DependencyObject;
        var otherSource=view.InputHitTest(outside) as DependencyObject;
        if(GuiRenderService.FindLocalPageTouchTarget(view,source,point) is not {} target||target.Layout!=layout||target.Parent!=panel||target.Page!=first||!ReferenceEquals(target.Visual.Tag,panel))throw new Exception("Rendered touch target missing.");
        if(GuiRenderService.FindLocalPageTouchTarget(view,buttonSource,button)!=null)throw new Exception("Interactive child swipe was not preserved.");
        if(GuiRenderService.FindLocalPageTouchTarget(view,source,outside)!=null||GuiRenderService.FindLocalPageTouchTarget(view,otherSource,point)!=null)throw new Exception("Mismatched touch target accepted.");
        layout.TouchInputEnabled=false;
        if(GuiRenderService.FindLocalPageTouchTarget(view,source,point)!=null||GuiRenderService.FindLocalPageWheelTarget(view,source,point)==null)throw new Exception("Touch and wheel controls were conflated.");
        layout.TouchInputEnabled=true;layout.CurrentPageIndex=2;
        var old=view;view=Render();
        if(GuiRenderService.FindLocalPageTouchTarget(view,source,point)!=null||GuiRenderService.FindLocalPageTouchTarget(view,view.InputHitTest(point) as DependencyObject,point) is not {} next||next.Page!=second||ReferenceEquals(next.Visual,target.Visual))throw new Exception("Stale touch target accepted.");
        Console.WriteLine("LOCAL_PAGE_TOUCH_VISUAL_OK");
    }
}

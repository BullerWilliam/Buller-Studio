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
        panel.Children.AddRange([layout,first,second]);
        var other=new SceneNode {Type="Frame",Name="Other",Position=[120,0,0],Size=[40,40,0],BorderSizePixel=0};
        scene.Gui.Children[0].Children.AddRange([panel,other]);
        Canvas Render()
        {
            var viewport=GuiRenderService.Render(scene,true,180,120);
            viewport.Measure(new Size(180,120));viewport.Arrange(new Rect(0,0,180,120));viewport.UpdateLayout();
            return viewport;
        }
        var view=Render();
        var point=new Point(20,20);
        var outside=new Point(135,20);
        var source=view.InputHitTest(point) as DependencyObject;
        var otherSource=view.InputHitTest(outside) as DependencyObject;
        if(GuiRenderService.FindLocalPageWheelTarget(view,source,point) is not {} target
            ||target.Layout!=layout||target.Parent!=panel)throw new Exception("Rendered page wheel target missing.");
        if(GuiRenderService.FindLocalPageWheelTarget(view,source,outside)!=null
            ||GuiRenderService.FindLocalPageWheelTarget(view,otherSource,point)!=null)throw new Exception("Mismatched hit ancestry accepted.");
        layout.ScrollWheelInputEnabled=false;
        if(GuiRenderService.FindLocalPageWheelTarget(view,source,point)!=null)throw new Exception("Disabled page accepted.");
        layout.ScrollWheelInputEnabled=true;
        panel.Visible=false;
        var old=view;view=Render();
        if(GuiRenderService.FindLocalPageWheelTarget(view,source,point)!=null)throw new Exception("Stale visual accepted.");
        Console.WriteLine("LOCAL_PAGE_WHEEL_VISUAL_OK");
    }
}

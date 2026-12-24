using BullerStudio.Models;
using BullerStudio.Services;
using System.Windows;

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
        scene.Gui.Children[0].Children.Add(panel);
        System.Windows.Controls.Canvas Render()
        {
            var viewport=GuiRenderService.Render(scene,true,180,120);
            viewport.Measure(new Size(180,120));
            viewport.Arrange(new Rect(0,0,180,120));
            viewport.UpdateLayout();
            return viewport;
        }
        var view=Render();
        if(GuiRenderService.GetVisibleLocalPage(view,layout,panel)!=first)throw new Exception("Initial rendered page missing.");
        layout.CurrentPageIndex=2;
        if(GuiRenderService.GetVisibleLocalPage(view,layout,panel)!=first)throw new Exception("Old rendered frame confused with new target page.");
        view=Render();
        if(GuiRenderService.GetVisibleLocalPage(view,layout,panel)!=second)throw new Exception("New rendered page missing.");
        second.Position=[150,0,0];
        view=Render();
        if(GuiRenderService.GetVisibleLocalPage(view,layout,panel)!=null)throw new Exception("Page outside parent clipping region counted as visible.");
        second.Position=[90,0,0];
        view=Render();
        if(GuiRenderService.GetVisibleLocalPage(view,layout,panel)!=second)throw new Exception("Partially visible page incorrectly hidden.");
        panel.Visible=false;
        view=Render();
        if(GuiRenderService.GetVisibleLocalPage(view,layout,panel)!=null)throw new Exception("Hidden container still counted.");
        Console.WriteLine("LOCAL_PAGE_VISIBILITY_VISUAL_OK");
    }
}

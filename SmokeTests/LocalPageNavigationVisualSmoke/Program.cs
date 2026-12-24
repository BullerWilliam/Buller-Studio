using BullerStudio.Models;
using BullerStudio.Services;
using System.Windows;

internal static class Program
{
    [STAThread]
    public static void Main()
    {
        var scene=new GameProject();
        var container=new SceneNode {Type="Frame",Name="Container",Size=[130,100,0],BorderSizePixel=0};
        var layout=new SceneNode {Type="UIPageLayout",Name="Pages",SortOrder="Name",CurrentPageIndex=2,Circular=false};
        var a=new SceneNode {Type="Frame",Name="Alpha",Size=[50,40,0],BorderSizePixel=0};
        var b=new SceneNode {Type="Frame",Name="Beta",Size=[60,50,0],BorderSizePixel=0};
        var hidden=new SceneNode {Type="Frame",Name="AHidden",Visible=false,Size=[80,80,0],BorderSizePixel=0};
        var folder=new SceneNode {Type="Folder",Name="Folder"};
        var nested=new SceneNode {Type="Frame",Name="AChild",Size=[90,90,0],BorderSizePixel=0};
        folder.Children.Add(nested);
        container.Children.AddRange([layout,b,hidden,folder,a]);
        scene.Gui.Children[0].Children.Add(container);
        System.Windows.Controls.Canvas Render()
        {
            var viewport=GuiRenderService.Render(scene,true,200,130);
            viewport.Measure(new Size(200,130));
            viewport.Arrange(new Rect(0,0,200,130));
            viewport.UpdateLayout();
            return viewport;
        }
        var view=Render();
        bool Shown(SceneNode node)=>GuiRenderService.GetGuiAbsoluteGeometry(view,node)[2]>0;
        if(!Shown(b)||Shown(a)||Shown(hidden)||Shown(nested))throw new Exception("Displayed page does not match sorted visible direct siblings.");
        layout.CurrentPageIndex=1;
        view=Render();
        if(!Shown(a)||Shown(b)||Shown(nested))throw new Exception("Page switching rendered the wrong sibling.");
        Console.WriteLine("LOCAL_PAGE_NAVIGATION_VISUAL_OK");
    }
}

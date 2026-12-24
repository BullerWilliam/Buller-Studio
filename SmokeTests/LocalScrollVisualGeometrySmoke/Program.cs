using BullerStudio.Models;
using BullerStudio.Services;
using System.Windows;

internal static class Program
{
    [STAThread]
    public static void Main()
    {
        var scene = new GameProject();
        var screen = scene.Gui.Children[0];
        var scroll=new SceneNode {Type="ScrollingFrame",Name="Scroll",Position=[0,0,0],Size=[120,100,0],CanvasSize=[300,250],ScrollingDirection="XY",BorderSizePixel=0};
        var automatic=new SceneNode {Type="ScrollingFrame",Name="Auto",Position=[130,0,0],Size=[100,80,0],CanvasSize=[0,0],AutomaticCanvasSize="XY",ScrollingDirection="XY",BorderSizePixel=0};
        automatic.Children.Add(new SceneNode {Type="UIScale",Name="Scale",Scale=2});
        automatic.Children.Add(new SceneNode {Type="Frame",Name="Child",Position=[120,110,0],Size=[40,30,0],BorderSizePixel=0});
        screen.Children.AddRange([scroll,automatic]);
        var viewport=GuiRenderService.Render(scene,true,400,300);
        viewport.Measure(new Size(400,300));
        viewport.Arrange(new Rect(0,0,400,300));
        viewport.UpdateLayout();
        var first=GuiRenderService.GetGuiScrollGeometry(viewport,scroll);
        if(Math.Abs(first[0]-300)>.001 || Math.Abs(first[1]-250)>.001 || first[2]<=0 || first[2]>=120 || first[3]<=0 || first[3]>=100)
            throw new Exception("Rendered scroll extent/window mismatch: "+string.Join(",",first));
        var second=GuiRenderService.GetGuiScrollGeometry(viewport,automatic);
        if(Math.Abs(second[0]-320)>.001 || Math.Abs(second[1]-280)>.001 || second[2]<=0 || second[2]>=200 || second[3]<=0 || second[3]>=160)
            throw new Exception("Scaled automatic scroll geometry mismatch: "+string.Join(",",second));
        Console.WriteLine("LOCAL_SCROLL_VISUAL_GEOMETRY_OK");
    }
}

using BullerStudio.Models;
using BullerStudio.Services;
using System.Windows;

internal static class Program
{
    [STAThread]
    public static void Main()
    {
        var scene=new GameProject();
        var text=new SceneNode {Type="TextButton",Name="Text",Text="Text",Size=[100,40,0]};
        var image=new SceneNode {Type="ImageButton",Name="Image",Position=[0,50,0],Size=[100,40,0]};
        var disabled=new SceneNode {Type="TextButton",Name="Disabled",GuiInteractable=false,Position=[0,100,0],Size=[100,40,0]};
        scene.Gui.Children[0].Children.AddRange([text,image,disabled]);
        var viewport=GuiRenderService.Render(scene,true,240,180);
        viewport.Measure(new Size(240,180));viewport.Arrange(new Rect(0,0,240,180));viewport.UpdateLayout();
        var a=new Point(20,20);var b=new Point(20,60);var c=new Point(20,120);var outside=new Point(180,160);
        var sourceA=viewport.InputHitTest(a) as DependencyObject;
        var sourceB=viewport.InputHitTest(b) as DependencyObject;
        var sourceC=viewport.InputHitTest(c) as DependencyObject;
        if(GuiRenderService.ResolveLocalGuiMouseButton(viewport,sourceA,a)!=text
            ||GuiRenderService.ResolveLocalGuiMouseButton(viewport,sourceB,b)!=image)
            throw new Exception("Mouse source and hit target resolution failed.");
        if(GuiRenderService.ResolveLocalGuiMouseButton(viewport,sourceA,b)!=null
            ||GuiRenderService.ResolveLocalGuiMouseButton(viewport,sourceA,outside)!=null
            ||GuiRenderService.ResolveLocalGuiMouseButton(viewport,sourceC,c)!=null
            ||GuiRenderService.ResolveLocalGuiMouseButton(viewport,sourceA,new Point(-1,20))!=null)
            throw new Exception("Mismatched/captured/disabled/outside pointer accepted.");
        Console.WriteLine("LOCAL_PRIMARY_MOUSE_VISUAL_OK");
    }
}

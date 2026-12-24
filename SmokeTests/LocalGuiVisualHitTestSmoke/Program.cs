using BullerStudio.Models;
using BullerStudio.Services;
using System.Windows;

internal static class Program
{
    [STAThread]
    public static void Main()
    {
        var project = new GameProject();
        var screen=project.Gui.Children[0];
        var back=new SceneNode { Type="Frame", Name="Back", Position=[20,20,0], Size=[100,100,0], ZIndex=1 };
        var front=new SceneNode { Type="TextButton", Name="Front", Position=[30,30,0], Size=[60,60,0], ZIndex=3, BackgroundTransparency=1 };
        var hidden=new SceneNode { Type="Frame", Name="Hidden", Position=[30,30,0], Size=[60,60,0], ZIndex=9, Visible=false };
        var parent=new SceneNode {Type="Frame",Name="Parent",Position=[130,20,0],Size=[40,40,0],ClipsDescendants=true};
        var clipped=new SceneNode {Type="Frame",Name="Clipped",Position=[25,25,0],Size=[50,50,0]};
        parent.Children.Add(clipped);
        screen.Children.AddRange([back,front,hidden,parent]);
        var viewport=GuiRenderService.Render(project,true,240,180);
        viewport.Measure(new Size(240,180));
        viewport.Arrange(new Rect(0,0,240,180));
        viewport.UpdateLayout();
        var overlapping = GuiRenderService.GetGuiObjectsAtPosition(viewport,50,50);
        if(!overlapping.SequenceEqual(new[]{front,back})) throw new Exception("Rendered GUI z-order or transparent frame hit failed.");
        if(GuiRenderService.GetGuiObjectsAtPosition(viewport,184,64).Contains(clipped)) throw new Exception("Clipped GUI was returned.");
        if(GuiRenderService.GetGuiObjectsAtPosition(viewport,-1,50).Count!=0) throw new Exception("Out-of-viewport GUI was returned.");
        Console.WriteLine("LOCAL_GUI_VISUAL_HIT_TEST_OK");
    }
}

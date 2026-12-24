using BullerStudio.Models;
using BullerStudio.Services;
using System.Windows;

internal static class Program
{
    [STAThread]
    public static void Main()
    {
        var scene=new GameProject();
        var parent=new SceneNode {Type="Frame",Name="Frame",Size=[100,60,0],Position=[60,60,0],Rotation=[0,0,90],BorderSizePixel=0};
        var detector=new SceneNode {Type="UIDragDetector",Name="Drag",GuiDragStyle="TranslateLine",GuiDragAxis=[1,0]};
        parent.Children.Add(detector);
        scene.Gui.Children[0].Children.Add(parent);
        var viewport=GuiRenderService.Render(scene,true,300,200,propertyChanged:(_,_)=>{});
        viewport.Measure(new Size(300,200));
        viewport.Arrange(new Rect(0,0,300,200));
        viewport.UpdateLayout();
        var geometry=GuiRenderService.GetGuiAbsoluteGeometry(viewport,parent);
        if(geometry.Length<5||Math.Abs(geometry[4]-90)>.001)throw new Exception("Actual rotated drag visual mismatch.");
        var delta=LocalGuiDragProjection.Project(detector.GuiDragStyle,detector.GuiDragAxis,parent.Rotation[2],20,35);
        if(Math.Abs(delta.X)>.001||Math.Abs(delta.Y-35)>.001)throw new Exception("Rotated visual axis projection mismatch.");
        Console.WriteLine("LOCAL_GUI_DRAG_AXIS_VISUAL_OK");
    }
}

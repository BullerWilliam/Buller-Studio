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
        var frame = new SceneNode { Type="Frame", Name="Frame", Position=[20,30,0], Size=[100,80,0], BorderSizePixel=0 };
        var child = new SceneNode { Type="TextLabel", Name="Child", Position=[10,15,0], Size=[30,20,0], BorderSizePixel=0 };
        var rotated = new SceneNode { Type="Frame", Name="Scaled", Position=[120,90,0], AnchorPoint=[.5f,.5f], Size=[60,30,0], Rotation=[0,0,25], BorderSizePixel=0 };
        rotated.Children.Add(new SceneNode { Type="UIScale", Name="UIScale", Scale=2 });
        frame.Children.Add(child);
        var nestedParent = new SceneNode { Type="Frame",Name="Nested",Position=[0,120,0],Size=[80,40,0],Rotation=[0,0,350],BorderSizePixel=0 };
        var nestedChild = new SceneNode { Type="Frame",Name="NestedChild",Position=[5,5,0],Size=[25,15,0],Rotation=[0,0,35],BorderSizePixel=0 };
        nestedParent.Children.Add(nestedChild);
        screen.Children.AddRange([frame,rotated,nestedParent]);
        var viewport=GuiRenderService.Render(scene,true,240,180);
        viewport.Measure(new Size(240,180));
        viewport.Arrange(new Rect(0,0,240,180));
        viewport.UpdateLayout();
        void Check(SceneNode target, params double[] expected)
        {
            var actual=GuiRenderService.GetGuiAbsoluteGeometry(viewport,target);
            if(actual.Zip(expected,(a,b)=>Math.Abs(a-b)).Any(delta=>delta>.001)) throw new Exception(target.Name+": "+string.Join(",",actual));
        }
        Check(screen,0,0,240,180);
        Check(frame,20,30,100,80);
        Check(child,30,45,30,20);
        Check(rotated,60,60,120,60);
        if(Math.Abs(GuiRenderService.GetGuiAbsoluteGeometry(viewport,rotated)[4]-25)>.001
            || Math.Abs(GuiRenderService.GetGuiAbsoluteGeometry(viewport,nestedChild)[4]-385)>.001)
            throw new Exception("Rendered GUI absolute rotation mismatch.");
        Console.WriteLine("LOCAL_GUI_VISUAL_GEOMETRY_OK");
    }
}

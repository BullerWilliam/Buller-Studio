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
        screen.Children.AddRange([frame,rotated]);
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
        Console.WriteLine("LOCAL_GUI_VISUAL_GEOMETRY_OK");
    }
}

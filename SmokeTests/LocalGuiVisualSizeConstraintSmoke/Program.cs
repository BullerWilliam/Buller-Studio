using BullerStudio.Models;
using BullerStudio.Services;
using System.Windows;

internal static class Program
{
    [STAThread]
    public static void Main()
    {
        var scene = new GameProject();
        var parent = new SceneNode { Type="Frame", Name="Parent", Size=[200,100,0], BorderSizePixel=0 };
        var xy = new SceneNode { Type="Frame", Name="XY", SizeScale=[.5f,.5f], Size=[5,7,0], BorderSizePixel=0 };
        var xx = new SceneNode { Type="Frame", Name="XX", SizeScale=[.5f,.5f], Size=[5,7,0], SizeConstraint="RelativeXX", BorderSizePixel=0 };
        var yy = new SceneNode { Type="Frame", Name="YY", SizeScale=[.5f,.5f], Size=[5,7,0], SizeConstraint="RelativeYY", BorderSizePixel=0 };
        parent.Children.AddRange([xy,xx,yy]);
        scene.Gui.Children[0].Children.Add(parent);
        var viewport=GuiRenderService.Render(scene,true,400,300);
        viewport.Measure(new Size(400,300));
        viewport.Arrange(new Rect(0,0,400,300));
        viewport.UpdateLayout();
        void Check(SceneNode target,double w,double h)
        {
            var actual=GuiRenderService.GetGuiAbsoluteGeometry(viewport,target);
            if(Math.Abs(actual[2]-w)>.001 || Math.Abs(actual[3]-h)>.001)
                throw new Exception(target.Name+": "+string.Join(",",actual));
        }
        Check(xy,105,57);
        Check(xx,105,107);
        Check(yy,55,57);
        Console.WriteLine("LOCAL_GUI_VISUAL_SIZE_CONSTRAINT_OK");
    }
}

using BullerStudio.Models;
using BullerStudio.Services;
using System.Windows;

internal static class Program
{
    [STAThread]
    public static void Main()
    {
        var scene = new GameProject();
        var parent = new SceneNode {Type="Frame",Name="Parent",Size=[300,200,0],BorderSizePixel=0};
        var fitted = new SceneNode {Type="Frame",Name="Fitted",Size=[100,80,0],BorderSizePixel=0};
        var constraint = new SceneNode {Type="UIAspectRatioConstraint",AspectRatio=2,AspectType="FitWithinMaxSize",DominantAxis="Width"};
        fitted.Children.Add(constraint);
        parent.Children.Add(fitted);
        scene.Gui.Children[0].Children.Add(parent);
        void Check(double width,double height)
        {
            var viewport=GuiRenderService.Render(scene,true,500,400);
            viewport.Measure(new Size(500,400));viewport.Arrange(new Rect(0,0,500,400));viewport.UpdateLayout();
            var actual=GuiRenderService.GetGuiAbsoluteGeometry(viewport,fitted);
            if(Math.Abs(actual[2]-width)>.001||Math.Abs(actual[3]-height)>.001)
                throw new Exception("Unexpected fitted geometry: "+string.Join(",",actual));
        }
        Check(100,50);
        constraint.AspectType="ScaleWithParentSize";Check(300,150);
        constraint.DominantAxis="Height";constraint.AspectRatio=.5f;Check(100,200);
        Console.WriteLine("LOCAL_ASPECT_RATIO_VISUAL_OK");
    }
}

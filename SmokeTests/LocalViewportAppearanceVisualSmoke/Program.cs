using BullerStudio.Models;
using BullerStudio.Services;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Media3D;

internal static class Program
{
    [STAThread]
    public static void Main()
    {
        var scene=new GameProject();
        var frame=new SceneNode {Type="ViewportFrame",Name="Viewport",Size=[160,120,0],Color="#224466",BackgroundTransparency=.2f,
            ViewportAmbientColor="#123456",ViewportLightColor="#ABCDEF",ViewportLightDirection=[3,4,0],ImageTransparency=.65f,BorderSizePixel=0};
        var camera=new SceneNode {Type="ViewportCamera",Name="Camera",Position=[0,0,10],Rotation=[0,0,0],FieldOfView=55};
        frame.ViewportCurrentCameraId=camera.Id;
        frame.Children.Add(camera);
        frame.Children.Add(new SceneNode {Type="Part",Name="Part",Color="#FFFFFF",Size=[2,2,2]});
        scene.Gui.Children[0].Children.Add(frame);
        Viewport3D Render()
        {
            var viewport=GuiRenderService.Render(scene,true,180,140);
            viewport.Measure(new Size(180,140));viewport.Arrange(new Rect(0,0,180,140));viewport.UpdateLayout();
            var pending=new Stack<DependencyObject>();pending.Push(viewport);
            while(pending.TryPop(out var visual))
            {
                if(visual is Viewport3D item)return item;
                for(int i=0;i<VisualTreeHelper.GetChildrenCount(visual);i++)pending.Push(VisualTreeHelper.GetChild(visual,i));
            }
            throw new Exception("Rendered viewport missing.");
        }
        var view=Render();
        var group=(Model3DGroup)((ModelVisual3D)view.Children[0]).Content;
        var ambient=group.Children.OfType<AmbientLight>().Single();
        var direct=group.Children.OfType<DirectionalLight>().Single();
        if(ambient.Color!=Color.FromRgb(18,52,86)||direct.Color!=Color.FromRgb(171,205,239)
            ||Math.Abs(direct.Direction.X-.6)>.001||Math.Abs(direct.Direction.Y-.8)>.001||direct.Direction.Z!=0)
            throw new Exception("Actual viewport lighting values mismatch.");
        if(Math.Abs(view.Opacity-.35)>.001||view.Parent is not Grid {Opacity:1,Background:SolidColorBrush backdrop}
            ||backdrop.Color.R!=34||backdrop.Color.G!=68||backdrop.Color.B!=102||backdrop.Color.A!=204)
            throw new Exception("Viewport image opacity affected independent background.");
        frame.ViewportLightDirection=[0,0,0];
        frame.ImageTransparency=1;
        view=Render();
        group=(Model3DGroup)((ModelVisual3D)view.Children[0]).Content;
        if(group.Children.OfType<DirectionalLight>().Any()||!group.Children.OfType<AmbientLight>().Any()||view.Opacity!=0)
            throw new Exception("Zero light direction or full image transparency mismatch.");
        Console.WriteLine("LOCAL_VIEWPORT_APPEARANCE_VISUAL_OK");
    }
}

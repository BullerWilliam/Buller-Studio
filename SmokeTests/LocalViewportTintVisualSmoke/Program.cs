using BullerStudio.Models;
using BullerStudio.Services;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

internal static class Program
{
    [STAThread]
    public static void Main()
    {
        const int width=180,height=140;
        var scene=new GameProject();
        var frame=new SceneNode {Type="ViewportFrame",Name="Viewport",Size=[160,120,0],BackgroundTransparency=1,Color="#224466",
            ViewportAmbientColor="#FFFFFF",ViewportLightDirection=[0,0,0],BorderSizePixel=0};
        var camera=new SceneNode {Type="ViewportCamera",Name="Camera",Position=[0,0,10],Rotation=[0,0,0],FieldOfView=55};
        frame.ViewportCurrentCameraId=camera.Id;
        frame.Children.Add(camera);
        frame.Children.Add(new SceneNode {Type="Part",Name="WhitePart",Color="#FFFFFF",Size=[4,4,4]});
        scene.Gui.Children[0].Children.Add(frame);
        (Viewport3D View,byte[] Bytes) Render()
        {
            var viewport=GuiRenderService.Render(scene,true,width,height);
            viewport.Measure(new Size(width,height));viewport.Arrange(new Rect(0,0,width,height));viewport.UpdateLayout();
            var pending=new Stack<DependencyObject>();pending.Push(viewport);
            Viewport3D? native=null;
            while(pending.TryPop(out var visual))
            {
                if(visual is Viewport3D item){native=item;break;}
                for(int i=0;i<VisualTreeHelper.GetChildrenCount(visual);i++)pending.Push(VisualTreeHelper.GetChild(visual,i));
            }
            if(native is null)throw new Exception("Rendered viewport missing.");
            var bitmap=new RenderTargetBitmap(width,height,96,96,PixelFormats.Pbgra32);
            bitmap.Render(viewport);
            var pixels=new byte[width*height*4];bitmap.CopyPixels(pixels,width*4,0);
            return (native,pixels);
        }
        var neutral=Render();
        if(neutral.View.Effect is not null)throw new Exception("Default white viewport unnecessarily uses tint shader.");
        frame.ImageColor3="#4080C0";
        var tinted=Render();
        if(tinted.View.Effect is null||tinted.View.Parent is not Grid {Effect:null})
            throw new Exception("Tint effect is not isolated to the rendered viewport.");
        int pixel=-1;
        for(int i=0;i<neutral.Bytes.Length;i+=4)
            if(neutral.Bytes[i+3]>=240&&neutral.Bytes[i]>120&&neutral.Bytes[i+1]>120&&neutral.Bytes[i+2]>120)
            {pixel=i;break;}
        if(pixel<0)throw new Exception("No rendered white viewport sample.");
        var factors=new[]{192d/255,128d/255,64d/255,1d};
        for(int i=0;i<4;i++)if(Math.Abs(tinted.Bytes[pixel+i]-Math.Round(neutral.Bytes[pixel+i]*factors[i]))>4)
            throw new Exception("Viewport pixel tint mismatch.");
        frame.BackgroundTransparency=0;
        frame.ImageTransparency=1;
        var backdrop=Render();
        if(backdrop.View.Opacity!=0||backdrop.View.Parent is not Grid {Background:SolidColorBrush fill}||fill.Color!=Color.FromRgb(34,68,102))
            throw new Exception("Viewport tint/opacity altered its independent background.");
        var center=(60*width+80)*4;
        if(!backdrop.Bytes.AsSpan(center,4).ToArray().SequenceEqual(new byte[]{102,68,34,255}))
            throw new Exception("Hidden viewport did not preserve background pixel.");
        Console.WriteLine("LOCAL_VIEWPORT_TINT_VISUAL_OK");
    }
}

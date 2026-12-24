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
        var scene=new GameProject();
        var tint=new SceneNode {Type="CanvasGroup",Name="Tint",GroupColor3="#804020",GroupTransparency=.5f,Size=[80,80,0],
            BackgroundTransparency=1,BorderSizePixel=0};
        tint.Children.Add(new SceneNode {Type="Frame",Name="White",Color="#FFFFFF",Size=[60,60,0],BorderSizePixel=0});
        tint.Children.Add(new SceneNode {Type="Frame",Name="Overlap",Color="#FFFFFF",Position=[20,20,0],Size=[60,60,0],BorderSizePixel=0});
        var white=new SceneNode {Type="CanvasGroup",Name="White",GroupColor3="#FFFFFF",Position=[90,0,0],Size=[80,80,0],
            BackgroundTransparency=1,BorderSizePixel=0};
        white.Children.Add(new SceneNode {Type="Frame",Name="White",Color="#FFFFFF",Size=[80,80,0],BorderSizePixel=0});
        var outer=new SceneNode {Type="CanvasGroup",Name="Outer",GroupColor3="#80FFFF",Position=[180,0,0],Size=[80,80,0],
            BackgroundTransparency=1,BorderSizePixel=0};
        var inner=new SceneNode {Type="CanvasGroup",Name="Inner",GroupColor3="#FF80FF",Size=[80,80,0],
            BackgroundTransparency=1,BorderSizePixel=0};
        inner.Children.Add(new SceneNode {Type="Frame",Name="White",Color="#FFFFFF",Size=[80,80,0],BorderSizePixel=0});
        outer.Children.Add(inner);
        scene.Gui.Children[0].Children.AddRange([tint,white,outer]);
        var viewport=GuiRenderService.Render(scene,true,270,90);
        viewport.Measure(new Size(270,90));viewport.Arrange(new Rect(0,0,270,90));viewport.UpdateLayout();
        var pending=new Stack<DependencyObject>();pending.Push(viewport);
        var groups=new Dictionary<SceneNode,Border>();
        while(pending.TryPop(out var visual))
        {
            if(visual is Border {Tag:SceneNode node} border&&node.Type=="CanvasGroup")groups[node]=border;
            for(int i=0;i<VisualTreeHelper.GetChildrenCount(visual);i++)pending.Push(VisualTreeHelper.GetChild(visual,i));
        }
        if(groups[tint].Effect is null||groups[tint].Opacity!=.5||groups[white].Effect is not null||groups[outer].Effect is null||groups[inner].Effect is null)
            throw new Exception("CanvasGroup effect attachment mismatch.");
        var bitmap=new RenderTargetBitmap(270,90,96,96,PixelFormats.Pbgra32);
        bitmap.Render(viewport);
        void Pixel(int x,int y,params byte[] expected)
        {
            var bytes=new byte[4];
            bitmap.CopyPixels(new Int32Rect(x,y,1,1),bytes,4,0);
            if(!bytes.Zip(expected,(a,b)=>Math.Abs(a-b)<=3).All(v=>v))
                throw new Exception($"Tinted Pbgra32 pixel at {x},{y}: {string.Join(",",bytes)}, expected {string.Join(",",expected)}");
        }
        Pixel(10,10,16,32,64,128);
        Pixel(40,40,16,32,64,128);
        Pixel(10,70,0,0,0,0);
        Pixel(110,20,255,255,255,255);
        Pixel(200,20,255,128,128,255);
        Console.WriteLine("LOCAL_CANVAS_GROUP_TINT_VISUAL_OK");
    }
}

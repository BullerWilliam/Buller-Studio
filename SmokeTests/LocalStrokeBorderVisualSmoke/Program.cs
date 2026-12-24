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
        var frame=new SceneNode {Type="Frame",Name="Frame",Size=[100,60,0],Position=[30,30,0],BorderSizePixel=0,BackgroundTransparency=1};
        var child=new SceneNode {Type="Frame",Name="Child",Size=[12,10,0],Position=[5,7,0],BorderSizePixel=0};
        var outer=new SceneNode {Type="UIStroke",StrokeThickness=8,StrokeColor="#FF0000",StrokeBorderPosition="Outer",ZIndex=2};
        var inner=new SceneNode {Type="UIStroke",StrokeThickness=4,StrokeColor="#00FF00",StrokeBorderPosition="Inner",ZIndex=1,Transparency=.5f};
        var disabled=new SceneNode {Type="UIStroke",Enabled=false,StrokeThickness=20};
        frame.Children.AddRange([child,outer,inner,disabled,new SceneNode {Type="UICorner",CornerRadius=6}]);
        scene.Gui.Children[0].Children.Add(frame);
        var viewport=GuiRenderService.Render(scene,true,180,120);
        viewport.Measure(new Size(180,120));viewport.Arrange(new Rect(0,0,180,120));viewport.UpdateLayout();
        var bitmap=new RenderTargetBitmap(180,120,96,96,PixelFormats.Pbgra32);bitmap.Render(viewport);
        var pending=new Stack<DependencyObject>();pending.Push(viewport);
        Border? root=null;var overlays=new List<Border>();
        while(pending.TryPop(out var visual))
        {
            if(visual is Border item&&ReferenceEquals(item.Tag,frame))root=item;
            if(visual is Border {Tag:"LocalUIStrokeBorder"} overlay)overlays.Add(overlay);
            for(int i=VisualTreeHelper.GetChildrenCount(visual)-1;i>=0;i--)pending.Push(VisualTreeHelper.GetChild(visual,i));
        }
        if(root is null||root.BorderThickness.Left!=0||overlays.Count!=2)throw new Exception("Stroke consumed layout or disabled stroke rendered.");
        var a=overlays[0];var b=overlays[1];
        if(a.Width!=100||a.Height!=60||Canvas.GetLeft(a)!=0||a.BorderThickness.Left!=4||a.IsHitTestVisible||a.BorderBrush is not SolidColorBrush green||green.Color.G!=255||green.Color.A is <126 or >129)throw new Exception("Inner stroke geometry/color mismatch.");
        if(b.Width!=116||b.Height!=76||Canvas.GetLeft(b)!=-8||b.BorderThickness.Left!=8||b.CornerRadius.TopLeft!=14||b.IsHitTestVisible||b.BorderBrush is not SolidColorBrush red||red.Color.R!=255)throw new Exception("Outer stroke geometry/color mismatch.");
        var childGeometry=GuiRenderService.GetGuiAbsoluteGeometry(viewport,child);
        if(Math.Abs(childGeometry[0]-35)>.001||Math.Abs(childGeometry[1]-37)>.001||Math.Abs(childGeometry[2]-12)>.001||Math.Abs(childGeometry[3]-10)>.001)throw new Exception("Stroke shifted child layout.");
        var pixel=new byte[4];bitmap.CopyPixels(new Int32Rect(25,60,1,1),pixel,4,0);
        if(pixel[2]<200||pixel[3]<200)throw new Exception("Outer stroke pixel clipped unexpectedly.");
        Console.WriteLine("LOCAL_STROKE_BORDER_VISUAL_OK");
    }
}

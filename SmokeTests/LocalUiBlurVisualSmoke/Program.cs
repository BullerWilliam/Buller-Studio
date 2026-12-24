using BullerStudio.Models;
using BullerStudio.Services;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;

internal static class Program
{
    [STAThread]
    public static void Main()
    {
        var scene=new GameProject();var screen=scene.Gui.Children[0];
        var white=new SceneNode {Type="Frame",Name="White",Color="#FFFFFF",Size=[60,80,0],Position=[0,0,0],ZIndex=1,BorderSizePixel=0};
        var black=new SceneNode {Type="Frame",Name="Black",Color="#000000",Size=[60,80,0],Position=[60,0,0],ZIndex=1,BorderSizePixel=0};
        var target=new SceneNode {Type="Frame",Name="Target",BackgroundTransparency=1,Size=[80,60,0],Position=[20,10,0],ZIndex=2,BorderSizePixel=0};
        var blur=new SceneNode {Type="UIBlur",Name="Blur",Color="#FFFFFF",UiBlurStrength="Heavy",Transparency=0,Enabled=true};
        var child=new SceneNode {Type="Frame",Name="Child",Color="#FF0000",Size=[10,10,0],Position=[10,10,0],BorderSizePixel=0};
        target.Children.AddRange([blur,child]);
        var foreground=new SceneNode {Type="Frame",Name="Foreground",Color="#00FF00",Size=[10,10,0],Position=[90,45,0],ZIndex=3,BorderSizePixel=0};
        screen.Children.AddRange([target,white,black,foreground]);
        Canvas Render(){var view=GuiRenderService.Render(scene,true,140,100);view.Measure(new Size(140,100));view.Arrange(new Rect(0,0,140,100));view.UpdateLayout();return view;}
        IEnumerable<DependencyObject> Visuals(DependencyObject root){yield return root;for(int i=0;i<VisualTreeHelper.GetChildrenCount(root);i++)foreach(var childVisual in Visuals(VisualTreeHelper.GetChild(root,i)))yield return childVisual;}
        byte[] Pixels(Canvas view){var bitmap=new RenderTargetBitmap(140,100,96,96,PixelFormats.Pbgra32);bitmap.Render(view);var result=new byte[140*100*4];bitmap.CopyPixels(result,140*4,0);return result;}
        var view=Render();var overlay=Visuals(view).OfType<Canvas>().Single(item=>Equals(item.Tag,"LocalUIBlurBackdrop"));
        var plate=Visuals(overlay).OfType<Canvas>().Single(item=>item.Effect is BlurEffect);
        var sources=plate.Children.OfType<Border>().Select(item=>(item.Background as VisualBrush)?.Visual as FrameworkElement).Where(item=>item is not null).ToArray();
        if(overlay.IsHitTestVisible||overlay.Width!=80||overlay.Height!=60||Canvas.GetLeft(overlay)!=20||Panel.GetZIndex(overlay)!=2||((BlurEffect)plate.Effect).Radius!=16
            ||sources.Length!=2||sources.All(item=>!ReferenceEquals(item!.Tag,white))||sources.All(item=>!ReferenceEquals(item!.Tag,black))||sources.Any(item=>ReferenceEquals(item!.Tag,target)||ReferenceEquals(item!.Tag,foreground)))throw new Exception("Backdrop sources/effect geometry incorrect or recursive.");
        if(Visuals(view).OfType<Border>().Any(item=>ReferenceEquals(item.Tag,target)&&item.Effect is BlurEffect))throw new Exception("Foreground target was blurred.");
        var pixels=Pixels(view);
        int At(int x,int y,int c)=>pixels[(y*140+x)*4+c];
        if(At(59,40,2)<=10||At(59,40,2)>=245||At(34,24,2)<240||At(34,24,1)>10||At(94,49,1)<240||At(94,49,2)>10)throw new Exception("Backdrop edge not blurred or foreground descendants affected.");
        blur.UiBlurStrength="Light";blur.Color="#00FF00";blur.Transparency=.5f;view=Render();
        overlay=Visuals(view).OfType<Canvas>().Single(item=>Equals(item.Tag,"LocalUIBlurBackdrop"));
        plate=Visuals(overlay).OfType<Canvas>().Single(item=>item.Effect is BlurEffect);
        if(((BlurEffect)plate.Effect).Radius!=4||!Visuals(overlay).OfType<Canvas>().Any(item=>item.Effect is ShaderEffect))throw new Exception("Blur strength/tint not applied.");
        blur.Enabled=false;view=Render();if(Visuals(view).OfType<Canvas>().Any(item=>Equals(item.Tag,"LocalUIBlurBackdrop")))throw new Exception("Disabled blur still rendered.");
        Console.WriteLine("LOCAL_UI_BLUR_VISUAL_OK");
    }
}

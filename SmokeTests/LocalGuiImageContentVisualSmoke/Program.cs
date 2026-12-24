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
        var scene=new GameProject();var raw=new byte[]{255,0,0,255,0,0,255,128};var frame=new LocalGuiImageFrame(2,1,raw);
        var label=new SceneNode {Type="ImageLabel",Name="Label",Size=[80,40,0],BorderSizePixel=0,ImageColor3="#80FF40",ImageTransparency=.5f,LocalGuiImageFrame=frame};
        var button=new SceneNode {Type="ImageButton",Name="Button",Size=[80,40,0],Position=[90,0,0],BorderSizePixel=0,ScaleType="Tile",LocalGuiImageFrame=frame};
        scene.Gui.Children[0].Children.AddRange([label,button]);
        (BitmapSource Image,BitmapSource Tile) Render()
        {
            var view=GuiRenderService.Render(scene,true,180,90);
            view.Measure(new Size(180,90));view.Arrange(new Rect(0,0,180,90));view.UpdateLayout();
            var pending=new Stack<DependencyObject>();pending.Push(view);BitmapSource? image=null,tile=null;
            while(pending.TryPop(out var item))
            {
                if(item is Image {Source:BitmapSource bitmap})image=bitmap;
                if(item is Border {Background:ImageBrush {ImageSource:BitmapSource tileImage}})tile=tileImage;
                for(int i=0;i<VisualTreeHelper.GetChildrenCount(item);i++)pending.Push(VisualTreeHelper.GetChild(item,i));
            }
            return (image??throw new Exception("Memory image source missing."),tile??throw new Exception("Memory tile source missing."));
        }
        byte[] Pixels(BitmapSource source)
        {
            var bitmap=new FormatConvertedBitmap(source,PixelFormats.Bgra32,null,0);var bytes=new byte[bitmap.PixelWidth*bitmap.PixelHeight*4];bitmap.CopyPixels(bytes,bitmap.PixelWidth*4,0);return bytes;
        }
        void Near(byte[] actual,params byte[] expected)
        {
            if(actual.Length!=expected.Length||!actual.Zip(expected,(a,b)=>Math.Abs(a-b)<=1).All(x=>x))throw new Exception("Native memory image pixel mismatch.");
        }
        var first=Render();Near(Pixels(first.Image),0,0,128,128,64,0,0,64);Near(Pixels(first.Tile),0,0,255,255,255,0,0,128);
        if(!GuiRenderService.IsLocalImageLoaded(scene,label)||!GuiRenderService.IsLocalImageLoaded(scene,button))throw new Exception("Memory frame not recognized as loaded.");
        label.ImageRectOffset=[1,0];label.ImageRectSize=[1,1];var cropped=Render();
        if(cropped.Image.PixelWidth!=1||cropped.Image.PixelHeight!=1)throw new Exception("Memory image crop missing.");Near(Pixels(cropped.Image),64,0,0,64);
        raw[4]=0;raw[5]=255;raw[6]=0;raw[7]=255;
        var updated=Render();Near(Pixels(updated.Image),0,255,0,128);Near(Pixels(updated.Tile),0,0,255,255,0,255,0,255);
        label.LocalGuiImageFrame=null;if(GuiRenderService.IsLocalImageLoaded(scene,label))throw new Exception("Cleared frame still loaded.");
        Console.WriteLine("LOCAL_GUI_IMAGE_CONTENT_VISUAL_OK");
    }
}

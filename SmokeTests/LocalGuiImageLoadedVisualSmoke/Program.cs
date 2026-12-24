using BullerStudio.Models;
using BullerStudio.Services;
using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;

internal static class Program
{
    [STAThread]
    public static void Main()
    {
        var folder=Path.Combine(Path.GetTempPath(),"BullerImageLoaded-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        try
        {
            var scene=new GameProject {ProjectPath=folder};
            var assets=GameProjectStore.EnsureAssetsDirectory(scene);
            var pixel=BitmapSource.Create(1,1,96,96,PixelFormats.Bgra32,null,new byte[]{10,20,30,255},4);
            var encoder=new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(pixel));
            using(var output=File.Create(Path.Combine(assets,"good.png")))encoder.Save(output);
            File.WriteAllText(Path.Combine(assets,"corrupt.png"),"invalid image bytes");
            var label=new SceneNode {Type="ImageLabel",Asset="good.png",Visible=false};
            var button=new SceneNode {Type="ImageButton",Asset="good.png",HoverImage="missing.png",ImageTransparency=1};
            if(!GuiRenderService.IsLocalImageLoaded(scene,label)||!GuiRenderService.IsLocalImageLoaded(scene,button))throw new Exception("Valid primary local image did not decode.");
            foreach(var path in new[]{"","missing.png","corrupt.png","../good.png","rbxassetid://12345"})
            {
                label.Asset=path;
                if(GuiRenderService.IsLocalImageLoaded(scene,label))throw new Exception("Invalid or unsupported image reported loaded: "+path);
            }
            Console.WriteLine("LOCAL_GUI_IMAGE_LOADED_VISUAL_OK");
        }
        finally {Directory.Delete(folder,true);}
    }
}

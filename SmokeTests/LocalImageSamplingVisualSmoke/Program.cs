using BullerStudio.Models;
using BullerStudio.Services;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

internal static class Program
{
    [STAThread]
    public static void Main()
    {
        var folder=Path.Combine(Path.GetTempPath(),"BullerImageSampling-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        try
        {
            var scene=new GameProject {ProjectPath=folder};
            var assets=GameProjectStore.EnsureAssetsDirectory(scene);
            var pixels=new byte[4*4*4];
            for(int i=0;i<16;i++)
            {
                pixels[i*4]=(byte)(i%2==0?255:0);
                pixels[i*4+2]=(byte)(i%2==0?0:255);
                pixels[i*4+3]=255;
            }
            var bitmap=BitmapSource.Create(4,4,96,96,PixelFormats.Bgra32,null,pixels,16);
            var encoder=new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bitmap));
            using(var output=File.Create(Path.Combine(assets,"pixel.png")))encoder.Save(output);

            var sharp=new SceneNode {Type="ImageLabel",Name="Sharp",Asset="pixel.png",ImageResampleMode="Pixelated",Size=[80,80,0],BorderSizePixel=0};
            var smooth=new SceneNode {Type="ImageLabel",Name="Smooth",Asset="pixel.png",Position=[90,0,0],Size=[80,80,0],BorderSizePixel=0};
            var tiled=new SceneNode {Type="ImageLabel",Name="Tile",Asset="pixel.png",ScaleType="Tile",ImageResampleMode="Pixelated",
                ImageTileSizeScale=[.5f,.25f],ImageTileSizeOffset=[10,5],Position=[0,90,0],Size=[100,80,0],BorderSizePixel=0};
            var button=new SceneNode {Type="ImageButton",Name="TileButton",Asset="pixel.png",ScaleType="Tile",ImageResampleMode="Pixelated",
                ImageTileSizeScale=[.5f,.25f],ImageTileSizeOffset=[10,5],Position=[110,90,0],Size=[100,80,0],BorderSizePixel=0};
            var sliced=new SceneNode {Type="ImageLabel",Name="Slice",Asset="pixel.png",ScaleType="Slice",ImageResampleMode="Pixelated",
                SliceCenter=[1,1,3,3],Position=[220,0,0],Size=[80,80,0],BorderSizePixel=0};
            scene.Gui.Children[0].Children.AddRange([sharp,smooth,tiled,button,sliced]);
            var viewport=GuiRenderService.Render(scene,true,320,220);
            viewport.Measure(new Size(320,220));
            viewport.Arrange(new Rect(0,0,320,220));
            viewport.UpdateLayout();

            var images=new Dictionary<string,List<Image>>();
            var tiles=new Dictionary<string,Border>();
            var pending=new Stack<(DependencyObject Element,string? Owner)>();
            pending.Push((viewport,null));
            while(pending.TryPop(out var entry))
            {
                var owner=entry.Element is FrameworkElement {Tag:SceneNode model}?model.Name:entry.Owner;
                if(owner is not null && entry.Element is Image image && image.Source is not null)
                {
                    if(!images.TryGetValue(owner,out var list))images[owner]=list=[];
                    list.Add(image);
                }
                if(owner is not null && entry.Element is Border {Background:ImageBrush} tile)tiles.Add(owner,tile);
                for(int i=0;i<VisualTreeHelper.GetChildrenCount(entry.Element);i++)pending.Push((VisualTreeHelper.GetChild(entry.Element,i),owner));
            }
            if(images["Sharp"].Count!=1 || images["Smooth"].Count!=1 || images["Slice"].Count!=9
                || images["Sharp"].Concat(images["Slice"]).Any(image=>RenderOptions.GetBitmapScalingMode(image)!=BitmapScalingMode.NearestNeighbor)
                || RenderOptions.GetBitmapScalingMode(images["Smooth"][0])!=BitmapScalingMode.Linear)
                throw new Exception("Native image resampling mismatch.");
            foreach(var name in new[]{"Tile","TileButton"})
            {
                var tile=tiles[name];
                var brush=(ImageBrush)tile.Background;
                if(RenderOptions.GetBitmapScalingMode(tile)!=BitmapScalingMode.NearestNeighbor || brush.TileMode!=TileMode.Tile
                    || Math.Abs(brush.Viewport.Width-60)>.001 || Math.Abs(brush.Viewport.Height-25)>.001)
                    throw new Exception(name+" native tile viewport mismatch: "+brush.Viewport);
            }
            Console.WriteLine("LOCAL_IMAGE_SAMPLING_VISUAL_OK");
        }
        finally { Directory.Delete(folder,true); }
    }
}

using BullerStudio.Models;
using BullerStudio.Services;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;

internal static class Program
{
    [STAThread]
    public static void Main()
    {
        var scene=new GameProject();var screen=scene.Gui.Children[0];
        var label=new SceneNode {Type="TextLabel",GuiRichText=true,Text="<font transparency='.5'>A</font><font color='#FF0000' transparency='.25'>B</font><font transparency='1'>C</font>D",TextColor="#00FF00",TextTransparency=.25f,BackgroundTransparency=1,Size=[160,40,0],BorderSizePixel=0};
        var button=new SceneNode {Type="TextButton",GuiRichText=true,Text="<font transparency='.5'>Button</font>",TextColor="#0000FF",TextTransparency=.25f,Size=[160,40,0],Position=[0,45,0],BorderSizePixel=0};
        var box=new SceneNode {Type="TextBox",GuiRichText=true,Text="<font transparency='.5'>Box</font>",TextColor="#00FF00",TextTransparency=.25f,ClearTextOnFocus=false,Size=[160,40,0],Position=[0,90,0],BorderSizePixel=0};
        var gradient=new SceneNode {Type="TextLabel",GuiRichText=true,Text="<font transparency='.5'>Gradient</font>",TextColor="#FFFFFF",Size=[160,40,0],Position=[160,0,0],BorderSizePixel=0};
        gradient.Children.Add(new SceneNode {Type="UIGradient",StartColor="#FF0000",EndColor="#0000FF",Enabled=true});
        var strokeFull=new SceneNode {Type="TextLabel",GuiRichText=true,Text="<font color='#FF0000' transparency='0'>M</font>",TextSize=32,GuiTextStrokeTransparency=0,GuiTextStrokeColor3="#000000",BackgroundTransparency=1,Size=[80,45,0],Position=[160,55,0],BorderSizePixel=0};
        var strokeHidden=new SceneNode {Type="TextLabel",GuiRichText=true,Text="<font color='#FF0000' transparency='1'>M</font>",TextSize=32,GuiTextStrokeTransparency=0,GuiTextStrokeColor3="#000000",BackgroundTransparency=1,Size=[80,45,0],Position=[240,55,0],BorderSizePixel=0};
        screen.Children.AddRange([label,button,box,gradient,strokeFull,strokeHidden]);
        var view=GuiRenderService.Render(scene,true,340,150,textChanged:(_,_)=>{});view.Measure(new Size(340,150));view.Arrange(new Rect(0,0,340,150));view.UpdateLayout();
        var pending=new Stack<DependencyObject>();pending.Push(view);TextBlock? native=null,nativeButton=null,boxDisplay=null,gradientDisplay=null;
        while(pending.TryPop(out var item))
        {
            if(item is TextBlock block)
            {
                if(block.Text=="ABCD")native=block;
                if(block.Text=="Box"&&Equals(block.Tag,"LocalTextBoxRich"))boxDisplay=block;
                if(block.Text=="Gradient")gradientDisplay=block;
            }
            if(item is Button control&&control.Content is TextBlock content)nativeButton=content;
            for(int i=0;i<VisualTreeHelper.GetChildrenCount(item);i++)pending.Push(VisualTreeHelper.GetChild(item,i));
        }
        var runs=native?.Inlines.OfType<Run>().ToArray()??[];
        bool BrushMatches(Brush? brush,Color rgb,double opacity)=>brush is SolidColorBrush solid&&solid.Color.R==rgb.R&&solid.Color.G==rgb.G&&solid.Color.B==rgb.B&&Math.Abs(solid.Color.A/255d*solid.Opacity-opacity)<.005;
        if(runs.Length!=4||!BrushMatches(runs[0].Foreground,Colors.Lime,.375)||!BrushMatches(runs[1].Foreground,Colors.Red,.5625)||runs[2].Foreground is not SolidColorBrush invisible||invisible.Color.A*invisible.Opacity!=0||!BrushMatches(runs[3].Foreground,Colors.Lime,.75))
            throw new Exception("Rich transparency native run brush mismatch.");
        if(!BrushMatches(nativeButton?.Inlines.OfType<Run>().Single().Foreground,Colors.Blue,.375)||!BrushMatches(boxDisplay?.Inlines.OfType<Run>().Single().Foreground,Colors.Lime,.375))
            throw new Exception("Rich transparency button/input mismatch.");
        if(gradientDisplay?.Inlines.OfType<Run>().Single().Foreground is not GradientBrush grad||Math.Abs(grad.Opacity-.5)>.001||grad.GradientStops.Count<2)
            throw new Exception("Inherited gradient opacity not retained.");
        var pixels=new RenderTargetBitmap(340,150,96,96,PixelFormats.Pbgra32);pixels.Render(view);var bytes=new byte[340*150*4];pixels.CopyPixels(bytes,340*4,0);
        int RedPixels(int x0){var total=0;for(int y=55;y<100;y++)for(int x=x0;x<x0+80;x++){var i=(y*340+x)*4;if(bytes[i+2]>80&&bytes[i+1]<40&&bytes[i]<40&&bytes[i+3]>80)total++;}return total;}
        if(RedPixels(160)<=0||RedPixels(240)!=0)throw new Exception("Outlined text rich fill transparency not rendered.");
        var request=new LocalTextMeasureRequest("Half",20,"Segoe UI",400,false,0,0);
        var plain=GuiRenderService.MeasureLocalText(request,1);var styled=GuiRenderService.MeasureLocalText(request with {Text="<font transparency='1'>Half</font>",RichText=true},1);
        if(Math.Abs(plain.Width-styled.Width)>.01||Math.Abs(plain.Height-styled.Height)>.01)throw new Exception("Transparency altered text measurements.");
        Console.WriteLine("LOCAL_RICH_TEXT_TRANSPARENCY_VISUAL_OK");
    }
}

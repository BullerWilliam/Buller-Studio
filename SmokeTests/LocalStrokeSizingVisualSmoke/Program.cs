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
        var frame=new SceneNode {Type="Frame",Name="Frame",Size=[200,300,0],BorderSizePixel=0};
        var borderStroke=new SceneNode {Type="UIStroke",StrokeThickness=.1f,StrokeSizingMode="ScaledSize",StrokeColor="#FF0000"};
        frame.Children.Add(borderStroke);
        var label=new SceneNode {Type="TextLabel",Name="Label",Text="Text",Position=[220,0,0],Size=[120,80,0],TextSize=30,BorderSizePixel=0};
        var textStroke=new SceneNode {Type="UIStroke",StrokeThickness=.1f,StrokeSizingMode="ScaledSize",StrokeColor="#00FF00"};
        label.Children.Add(textStroke);
        scene.Gui.Children[0].Children.AddRange([frame,label]);
        void Check(double borderExpected,double penExpected)
        {
            var viewport=GuiRenderService.Render(scene,true,360,320);
            viewport.Measure(new Size(360,320));viewport.Arrange(new Rect(0,0,360,320));viewport.UpdateLayout();
            new RenderTargetBitmap(360,320,96,96,PixelFormats.Pbgra32).Render(viewport);
            var pending=new Stack<DependencyObject>();pending.Push(viewport);
            Border? border=null;Border? overlay=null;Visual? strokeVisual=null;
            while(pending.TryPop(out var visual))
            {
                if(visual is Border item&&ReferenceEquals(item.Tag,frame))border=item;
                if(visual is Border {Tag:"LocalUIStrokeBorder"} strokeBorder)overlay=strokeBorder;
                if(visual is Visual stroke&&visual.GetType().Name=="StrokeTextVisual")strokeVisual=stroke;
                for(int i=0;i<VisualTreeHelper.GetChildrenCount(visual);i++)pending.Push(VisualTreeHelper.GetChild(visual,i));
            }
            if(border is null||border.BorderThickness.Left!=0||overlay is null||Math.Abs(overlay.BorderThickness.Left-borderExpected)>.001||strokeVisual is null)
                throw new Exception("Native border sizing mismatch.");
            var pens=new List<Pen>();
            void Read(Drawing? drawing)
            {
                if(drawing is GeometryDrawing {Pen:Pen pen})pens.Add(pen);
                if(drawing is DrawingGroup group)foreach(var child in group.Children)Read(child);
            }
            Read(VisualTreeHelper.GetDrawing(strokeVisual));
            if(!pens.Any(pen=>Math.Abs(pen.Thickness-penExpected)<.001))
                throw new Exception("Actual contextual text pen sizing mismatch.");
        }
        Check(20,3);
        borderStroke.StrokeSizingMode=textStroke.StrokeSizingMode="FixedSize";
        Check(.1,.1);
        Console.WriteLine("LOCAL_STROKE_SIZING_VISUAL_OK");
    }
}

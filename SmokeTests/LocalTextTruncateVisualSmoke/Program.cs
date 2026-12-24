using BullerStudio.Models;
using BullerStudio.Services;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

internal static class Program
{
    [STAThread]
    public static void Main()
    {
        var scene=new GameProject();
        var label=new SceneNode {Type="TextLabel",Name="Label",Text="A very long sentence that should truncate at a word boundary",TextTruncate="AtEnd",TextSize=14,Size=[92,40,0],BorderSizePixel=0};
        var button=new SceneNode {Type="TextButton",Name="Button",Text="LongUnbrokenWordShouldBeTruncated",TextTruncate="SplitWord",TextSize=14,Size=[92,40,0],Position=[0,50,0],BorderSizePixel=0};
        var stroke=new SceneNode {Type="TextLabel",Name="Stroke",Text="LongUnbrokenWordShouldBeTruncated",TextTruncate="SplitWord",TextSize=14,Size=[92,40,0],Position=[110,0,0],BorderSizePixel=0,GuiTextStrokeTransparency=0};
        label.Children.Add(new SceneNode {Type="UIShadow",ShadowMode="Text",Enabled=true});
        scene.Gui.Children[0].Children.AddRange([label,button,stroke]);
        var viewport=GuiRenderService.Render(scene,true,250,120);
        viewport.Measure(new Size(250,120));
        viewport.Arrange(new Rect(0,0,250,120));
        viewport.UpdateLayout();
        var pending=new Stack<DependencyObject>();
        pending.Push(viewport);
        var labelBlocks=new List<TextBlock>();
        Button? nativeButton=null;
        var strokeBounds=Rect.Empty;
        while(pending.TryPop(out var visual))
        {
            if(visual is TextBlock block && block.Text==label.Text)labelBlocks.Add(block);
            if(visual is Button item)nativeButton=item;
            if(visual.GetType().Name=="StrokeTextVisual")
            {
                var target=new DrawingVisual();
                using(var context=target.RenderOpen())visual.GetType().GetMethod("OnRender",BindingFlags.Instance|BindingFlags.NonPublic)?.Invoke(visual,[context]);
                strokeBounds=VisualTreeHelper.GetDrawing(target)?.Bounds??Rect.Empty;
            }
            for(int i=0;i<VisualTreeHelper.GetChildrenCount(visual);i++)pending.Push(VisualTreeHelper.GetChild(visual,i));
        }
        if(labelBlocks.Count!=2||labelBlocks.Any(x=>x.TextTrimming!=TextTrimming.WordEllipsis))throw new Exception("Label/shadow native word trimming missing.");
        if(nativeButton?.Content is not TextBlock buttonText||buttonText.TextTrimming!=TextTrimming.CharacterEllipsis)throw new Exception("Button native character trimming missing.");
        if(strokeBounds.IsEmpty||strokeBounds.Width>94||strokeBounds.Width<=0)throw new Exception("Outlined geometry exceeds rendered width.");
        var metric=GuiRenderService.GetGuiTextMetrics(viewport,label);
        if(metric.Width<=92||metric.Fits)throw new Exception("Full text measurement was incorrectly replaced by truncated string.");
        Console.WriteLine("LOCAL_TEXT_TRUNCATE_VISUAL_OK");
    }
}

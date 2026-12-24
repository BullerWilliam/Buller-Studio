using BullerStudio.Models;
using BullerStudio.Services;
using System.Reflection;
using System.Windows;
using System.Windows.Media;

internal static class Program
{
    [STAThread]
    public static void Main()
    {
        var scene=new GameProject();
        var label=new SceneNode {Type="TextLabel",Name="Label",Text="Label",GuiTextStrokeColor3="#FF0000",GuiTextStrokeTransparency=.5f,TextTransparency=1,Size=[150,70,0],BorderSizePixel=0};
        label.Children.Add(new SceneNode {Type="UIStroke",StrokeApplyMode="Contextual",StrokeColor="#00FF00",StrokeThickness=3,Transparency=.25f,Enabled=true});
        var button=new SceneNode {Type="TextButton",Name="Button",Text="Button",GuiTextStrokeColor3="#0000FF",GuiTextStrokeTransparency=0,Position=[0,80,0],Size=[150,70,0],BorderSizePixel=0};
        var box=new SceneNode {Type="TextBox",Name="Box",Text="Box",GuiTextStrokeColor3="#FFFFFF",GuiTextStrokeTransparency=.75f,Position=[0,160,0],Size=[150,70,0],BorderSizePixel=0};
        var plain=new SceneNode {Type="TextLabel",Name="Plain",Text="Plain",Position=[160,0,0],Size=[150,70,0],BorderSizePixel=0};
        scene.Gui.Children[0].Children.AddRange([label,button,box,plain]);
        var viewport=GuiRenderService.Render(scene,true,340,260);
        viewport.Measure(new Size(340,260));
        viewport.Arrange(new Rect(0,0,340,260));
        viewport.UpdateLayout();
        var pending=new Stack<DependencyObject>();
        pending.Push(viewport);
        var colors=new List<Color>();
        var outlined=0;
        void Collect(Drawing drawing)
        {
            if(drawing is GeometryDrawing {Pen.Brush:SolidColorBrush brush})colors.Add(brush.Color);
            if(drawing is DrawingGroup group)foreach(var child in group.Children)Collect(child);
        }
        while(pending.TryPop(out var visual))
        {
            if(visual.GetType().Name=="StrokeTextVisual")
            {
                outlined++;
                var target=new DrawingVisual();
                using(var context=target.RenderOpen())
                    visual.GetType().GetMethod("OnRender",BindingFlags.Instance|BindingFlags.NonPublic)?.Invoke(visual,[context]);
                if(VisualTreeHelper.GetDrawing(target) is { } drawing)Collect(drawing);
            }
            for(int i=0;i<VisualTreeHelper.GetChildrenCount(visual);i++)pending.Push(VisualTreeHelper.GetChild(visual,i));
        }
        if(outlined!=3 || !colors.Contains(Color.FromArgb(239,255,0,0)) || !colors.Contains(Color.FromArgb(191,0,255,0))
            || !colors.Contains(Colors.Blue)||!colors.Contains(Color.FromArgb(174,255,255,255)))
            throw new Exception("Actual legacy/custom outline geometry mismatch: "+string.Join(",",colors));
        foreach(var target in new[]{label,button,box,plain})
        {
            var metrics=GuiRenderService.GetGuiTextMetrics(viewport,target);
            if(metrics.Width<=0 || metrics.Height<=0)throw new Exception("Text bounds lost: "+target.Name);
        }
        if(label.Children.Count!=1||button.Children.Count!=0||box.Children.Count!=0)
            throw new Exception("Synthetic outline leaked into authored tree.");
        Console.WriteLine("LOCAL_TEXT_STROKE_VISUAL_OK");
    }
}

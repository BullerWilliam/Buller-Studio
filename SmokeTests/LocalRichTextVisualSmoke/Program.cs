using BullerStudio.Models;
using BullerStudio.Services;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

internal static class Program
{
    [STAThread]
    public static void Main()
    {
        var scene=new GameProject();
        var label=new SceneNode {Type="TextLabel",Name="Label",GuiRichText=true,Text="<b>A</b><i><u>B</u></i><font color='#FF0000'>C</font><br/>&lt;D&gt;",Size=[180,80,0],BorderSizePixel=0};
        var button=new SceneNode {Type="TextButton",Name="Button",GuiRichText=true,Text="<s>Button</s>",Size=[150,45,0],Position=[0,85,0],BorderSizePixel=0};
        var stroke=new SceneNode {Type="TextLabel",Name="Stroke",GuiRichText=true,GuiTextStrokeTransparency=0,Text="<b>Stroke</b>",Size=[150,45,0],Position=[180,0,0],BorderSizePixel=0};
        scene.Gui.Children[0].Children.AddRange([label,button,stroke]);
        var viewport=GuiRenderService.Render(scene,true,340,150);
        viewport.Measure(new Size(340,150));viewport.Arrange(new Rect(0,0,340,150));viewport.UpdateLayout();
        var pending=new Stack<DependencyObject>();pending.Push(viewport);
        TextBlock? native=null;TextBlock? nativeButton=null;TextBlock? strokeProbe=null;
        while(pending.TryPop(out var visual))
        {
            if(visual is TextBlock block && block.Text=="ABC\n<D>")native=block;
            if(visual is Button item)nativeButton=item.Content as TextBlock;
            if(visual.GetType().Name=="StrokeTextVisual")strokeProbe=visual.GetType().GetMethod("CreateMeasurementProbe",BindingFlags.Instance|BindingFlags.Public)?.Invoke(visual,null) as TextBlock;
            for(int i=0;i<VisualTreeHelper.GetChildrenCount(visual);i++)pending.Push(VisualTreeHelper.GetChild(visual,i));
        }
        var runs=native?.Inlines.OfType<Run>().ToArray()??[];
        if(runs.Length<3||runs[0].Text!="A"||runs[0].FontWeight!=FontWeights.Bold||runs[1].FontStyle!=FontStyles.Italic
            ||runs[1].TextDecorations.Count!=1||runs[2].Foreground is not SolidColorBrush brush||brush.Color!=Colors.Red)
            throw new Exception("RichText rendered run formatting missing.");
        if(nativeButton?.Text!="Button"||nativeButton.Inlines.OfType<Run>().Single().TextDecorations.Count!=1)throw new Exception("Rich button strike missing.");
        if(strokeProbe?.Text!="Stroke"||strokeProbe.Inlines.OfType<Run>().Single().FontWeight!=FontWeights.Bold)throw new Exception("Rich outlined text measurement mismatch.");
        Console.WriteLine("LOCAL_RICH_TEXT_VISUAL_OK");
    }
}

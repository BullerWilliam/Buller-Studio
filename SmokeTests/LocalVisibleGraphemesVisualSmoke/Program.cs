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
        var label=new SceneNode {Type="TextLabel",Name="Label",GuiRichText=true,Text="<b>A👨‍👩‍👧‍👦</b><font color='#FF0000'>éZ</font>",MaxVisibleGraphemes=2,Size=[220,60,0],BorderSizePixel=0};
        var button=new SceneNode {Type="TextButton",Name="Button",Text="ABCD",MaxVisibleGraphemes=0,Size=[150,45,0],Position=[0,65,0],BorderSizePixel=0};
        var stroke=new SceneNode {Type="TextLabel",Name="Stroke",Text="ABCDE",MaxVisibleGraphemes=0,GuiTextStrokeTransparency=0,Size=[150,45,0],Position=[225,0,0],BorderSizePixel=0};
        scene.Gui.Children[0].Children.AddRange([label,button,stroke]);
        Canvas Render()
        {
            var viewport=GuiRenderService.Render(scene,true,400,150);
            viewport.Measure(new Size(400,150));viewport.Arrange(new Rect(0,0,400,150));viewport.UpdateLayout();
            return viewport;
        }
        var view=Render();
        var pending=new Stack<DependencyObject>();pending.Push(view);
        TextBlock? native=null;TextBlock? nativeButton=null;TextBlock? strokeProbe=null;
        while(pending.TryPop(out var visual))
        {
            if(visual is TextBlock block && block.Text=="A👨‍👩‍👧‍👦éZ")native=block;
            if(visual is Button item)nativeButton=item.Content as TextBlock;
            if(visual.GetType().Name=="StrokeTextVisual")strokeProbe=visual.GetType().GetMethod("CreateMeasurementProbe",BindingFlags.Instance|BindingFlags.Public)?.Invoke(visual,null) as TextBlock;
            for(int i=0;i<VisualTreeHelper.GetChildrenCount(visual);i++)pending.Push(VisualTreeHelper.GetChild(visual,i));
        }
        var runs=native?.Inlines.OfType<Run>().ToArray()??[];
        bool Hidden(Run run)=>run.Foreground is SolidColorBrush brush&&brush.Color.A==0;
        if(runs.Length!=2||runs[0].Text!="A👨‍👩‍👧‍👦"||runs[0].FontWeight!=FontWeights.Bold||Hidden(runs[0])
            ||runs[1].Text!="éZ"||!Hidden(runs[1]))throw new Exception("Rich Unicode grapheme visibility mismatch.");
        if(nativeButton?.Text!="ABCD"||nativeButton.Inlines.OfType<Run>().Any(run=>!Hidden(run)))throw new Exception("Zero limit did not hide button text.");
        if(strokeProbe?.Text!="ABCDE")throw new Exception("Outlined text measurement lost hidden characters.");
        var limited=GuiRenderService.GetGuiTextMetrics(view,label);
        var buttonLimited=GuiRenderService.GetGuiTextMetrics(view,button);
        var strokeLimited=GuiRenderService.GetGuiTextMetrics(view,stroke);
        label.MaxVisibleGraphemes=button.MaxVisibleGraphemes=stroke.MaxVisibleGraphemes=-1;
        view=Render();
        var full=GuiRenderService.GetGuiTextMetrics(view,label);
        var buttonFull=GuiRenderService.GetGuiTextMetrics(view,button);
        var strokeFull=GuiRenderService.GetGuiTextMetrics(view,stroke);
        void Compare((double Width,double Height,bool Fits) a,(double Width,double Height,bool Fits) b)
        {
            if(a.Width<=0||Math.Abs(a.Width-b.Width)>.5||Math.Abs(a.Height-b.Height)>.5||a.Fits!=b.Fits)
                throw new Exception("Grapheme visibility unexpectedly changed the full text layout.");
        }
        Compare(limited,full);Compare(buttonLimited,buttonFull);Compare(strokeLimited,strokeFull);
        Console.WriteLine("LOCAL_VISIBLE_GRAPHEMES_VISUAL_OK");
    }
}

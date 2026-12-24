using BullerStudio.Models;
using BullerStudio.Services;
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
        var label=new SceneNode {Type="TextLabel",Name="Label",GuiRichText=true,Text="<font face='Code'>A</font><font family='rbxasset://fonts/families/Garamond.json'>B</font><font face='ArialBold' weight='500'>C</font>D",Size=[180,50,0],BorderSizePixel=0};
        var button=new SceneNode {Type="TextButton",GuiRichText=true,Text="<font face='SourceSansItalic'>Button</font>",Size=[150,45,0],Position=[0,55,0],BorderSizePixel=0};
        var stroke=new SceneNode {Type="TextLabel",GuiRichText=true,GuiTextStrokeTransparency=0,Text="<font face='Code'>Stroke</font>",Size=[150,45,0],Position=[180,0,0],BorderSizePixel=0};
        var box=new SceneNode {Type="TextBox",GuiRichText=true,Text="<font face='Code'>Box</font>",ClearTextOnFocus=false,Size=[150,45,0],Position=[180,55,0],BorderSizePixel=0};
        scene.Gui.Children[0].Children.AddRange([label,button,stroke,box]);
        var viewport=GuiRenderService.Render(scene,true,340,150,textChanged:(_,_)=>{});
        viewport.Measure(new Size(340,150));viewport.Arrange(new Rect(0,0,340,150));viewport.UpdateLayout();
        var pending=new Stack<DependencyObject>();pending.Push(viewport);
        TextBlock? native=null,nativeButton=null,strokeProbe=null,boxDisplay=null;
        while(pending.TryPop(out var visual))
        {
            if(visual is TextBlock block&&block.Text=="ABCD")native=block;
            if(visual is TextBlock boxBlock&&boxBlock.Text=="Box"&&Equals(boxBlock.Tag,"LocalTextBoxRich"))boxDisplay=boxBlock;
            if(visual is Button item&&item.Content is TextBlock content)nativeButton=content;
            if(visual.GetType().Name=="StrokeTextVisual")strokeProbe=visual.GetType().GetMethod("CreateMeasurementProbe")?.Invoke(visual,null) as TextBlock;
            for(int i=0;i<VisualTreeHelper.GetChildrenCount(visual);i++)pending.Push(VisualTreeHelper.GetChild(visual,i));
        }
        var runs=native?.Inlines.OfType<Run>().ToArray()??[];
        if(runs.Length!=4||runs[0].FontFamily.Source!="Consolas"||runs[1].FontFamily.Source!="Times New Roman"||runs[2].FontFamily.Source!="Arial"||runs[2].FontWeight!=FontWeights.Medium||runs[3].FontFamily.Source!="Segoe UI")throw new Exception("Rich family native runs mismatch.");
        if(nativeButton?.Inlines.OfType<Run>().Single().FontStyle!=FontStyles.Italic||strokeProbe?.Inlines.OfType<Run>().Single().FontFamily.Source!="Consolas"||boxDisplay?.Inlines.OfType<Run>().Single().FontFamily.Source!="Consolas")throw new Exception("Rich family button/TextBox/outline paths mismatch.");
        var request=new LocalTextMeasureRequest("iiiiWWWW",20,"Segoe UI",400,false,0,0);
        var plain=GuiRenderService.MeasureLocalText(request with {NativeFamily="Consolas"},1);
        var rich=GuiRenderService.MeasureLocalText(request with {Text="<font face='Code'>iiiiWWWW</font>",RichText=true},1);
        var serif=GuiRenderService.MeasureLocalText(request with {NativeFamily="Times New Roman"},1);
        var richSerif=GuiRenderService.MeasureLocalText(request with {Text="<font family='rbxasset://fonts/families/Garamond.json'>iiiiWWWW</font>",RichText=true},1);
        bool Same((double Width,double Height) a,(double Width,double Height) b)=>Math.Abs(a.Width-b.Width)<.01&&Math.Abs(a.Height-b.Height)<.01;
        if(!Same(plain,rich)||!Same(serif,richSerif))throw new Exception("Rich family actual measurement mismatch.");
        Console.WriteLine("LOCAL_RICH_TEXT_FAMILY_VISUAL_OK");
    }
}

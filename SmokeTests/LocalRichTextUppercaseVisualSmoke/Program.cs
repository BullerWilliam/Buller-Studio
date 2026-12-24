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
        var scene=new GameProject();var screen=scene.Gui.Children[0];
        var label=new SceneNode {Type="TextLabel",GuiRichText=true,Text="a<uppercase><b>bc</b><uc>ø</uc></uppercase>d",Size=[150,45,0],BorderSizePixel=0};
        var button=new SceneNode {Type="TextButton",GuiRichText=true,Text="<uc>button</uc>",Size=[150,45,0],Position=[0,50,0],BorderSizePixel=0};
        var stroke=new SceneNode {Type="TextLabel",GuiRichText=true,GuiTextStrokeTransparency=0,Text="<uppercase>stroke</uppercase>",Size=[150,45,0],Position=[150,0,0],BorderSizePixel=0};
        var box=new SceneNode {Type="TextBox",GuiRichText=true,Text="<uc>box</uc>",ClearTextOnFocus=false,Size=[150,45,0],Position=[150,50,0],BorderSizePixel=0};
        box.Children.Add(new SceneNode {Type="UIShadow",ShadowMode="Text",Color="#000000"});
        screen.Children.AddRange([label,button,stroke,box]);
        var view=GuiRenderService.Render(scene,true,320,120,textChanged:(_,_)=>{});view.Measure(new Size(320,120));view.Arrange(new Rect(0,0,320,120));view.UpdateLayout();
        var pending=new Stack<DependencyObject>();pending.Push(view);TextBlock? native=null,nativeButton=null,strokeProbe=null;var boxDisplays=new List<TextBlock>();TextBox? input=null;
        while(pending.TryPop(out var item))
        {
            if(item is TextBlock block&&block.Text=="aBCØd")native=block;
            if(item is TextBlock display&&display.Text=="BOX"&&Equals(display.Tag,"LocalTextBoxRich"))boxDisplays.Add(display);
            if(item is TextBox nativeInput&&ReferenceEquals(nativeInput.Tag,box))input=nativeInput;
            if(item is Button control&&control.Content is TextBlock content)nativeButton=content;
            if(item.GetType().Name=="StrokeTextVisual")strokeProbe=item.GetType().GetMethod("CreateMeasurementProbe")?.Invoke(item,null) as TextBlock;
            for(int i=0;i<VisualTreeHelper.GetChildrenCount(item);i++)pending.Push(VisualTreeHelper.GetChild(item,i));
        }
        var runs=native?.Inlines.OfType<Run>().ToArray()??[];
        if(runs.Length!=4||runs[1].Text!="BC"||runs[1].FontWeight!=FontWeights.Bold||runs[2].Text!="Ø"||nativeButton?.Text!="BUTTON"||strokeProbe?.Text!="STROKE"||boxDisplays.Count<2||input?.Text!="<uc>box</uc>")throw new Exception("Uppercase native rich text paths mismatch.");
        var request=new LocalTextMeasureRequest("hello",20,"Segoe UI",400,false,0,0);
        var plain=GuiRenderService.MeasureLocalText(request with {Text="HELLO"},1);
        var rich=GuiRenderService.MeasureLocalText(request with {Text="<uppercase>hello</uppercase>",RichText=true},1);
        if(Math.Abs(plain.Width-rich.Width)>.01||Math.Abs(plain.Height-rich.Height)>.01)throw new Exception("Uppercase text measurement mismatch.");
        Console.WriteLine("LOCAL_RICH_TEXT_UPPERCASE_VISUAL_OK");
    }
}

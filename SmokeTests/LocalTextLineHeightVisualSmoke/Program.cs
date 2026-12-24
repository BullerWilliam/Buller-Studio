using BullerStudio.Models;
using BullerStudio.Services;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

internal static class Program
{
    [STAThread]
    public static void Main()
    {
        var scene=new GameProject();
        var plain=new SceneNode {Type="TextLabel",Name="Plain",Text="First\nSecond",TextSize=14,Size=[120,100,0],BorderSizePixel=0};
        var expanded=new SceneNode {Type="TextLabel",Name="Expanded",Text="Expanded\nSecond",TextSize=14,TextLineHeight=2,Size=[120,100,0],Position=[130,0,0],BorderSizePixel=0};
        expanded.Children.Add(new SceneNode {Type="UIShadow",ShadowMode="Text",Enabled=true});
        var button=new SceneNode {Type="TextButton",Name="Button",Text="Button\nSecond",TextSize=14,TextLineHeight=2,Size=[120,100,0],Position=[0,110,0],BorderSizePixel=0};
        var stroke=new SceneNode {Type="TextLabel",Name="Stroke",Text="Stroke\nSecond",TextSize=14,TextLineHeight=2,Size=[120,100,0],Position=[130,110,0],BorderSizePixel=0,GuiTextStrokeTransparency=0};
        scene.Gui.Children[0].Children.AddRange([plain,expanded,button,stroke]);
        var viewport=GuiRenderService.Render(scene,true,270,220);
        viewport.Measure(new Size(270,220));
        viewport.Arrange(new Rect(0,0,270,220));
        viewport.UpdateLayout();
        var pending=new Stack<DependencyObject>();
        pending.Push(viewport);
        var expandedBlocks=new List<TextBlock>();
        Button? nativeButton=null;
        while(pending.TryPop(out var visual))
        {
            if(visual is TextBlock block && block.Text==expanded.Text)expandedBlocks.Add(block);
            if(visual is Button item)nativeButton=item;
            for(int i=0;i<VisualTreeHelper.GetChildrenCount(visual);i++)pending.Push(VisualTreeHelper.GetChild(visual,i));
        }
        if(expandedBlocks.Count!=2||expandedBlocks.Any(x=>x.LineStackingStrategy!=LineStackingStrategy.BlockLineHeight || x.LineHeight<=x.FontSize))throw new Exception("Label/shadow line height not applied.");
        if(nativeButton?.Content is not TextBlock buttonText||buttonText.LineHeight<=buttonText.FontSize)throw new Exception("Button line height not applied.");
        var baseline=GuiRenderService.GetGuiTextMetrics(viewport,plain);
        foreach(var target in new[]{expanded,button,stroke})
        {
            var metrics=GuiRenderService.GetGuiTextMetrics(viewport,target);
            if(metrics.Height<=baseline.Height*1.35 || !metrics.Fits)throw new Exception("Line spacing missing from local text measurement: "+target.Name);
        }
        Console.WriteLine("LOCAL_TEXT_LINE_HEIGHT_VISUAL_OK");
    }
}

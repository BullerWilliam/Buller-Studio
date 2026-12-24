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
        var label=new SceneNode {Type="TextLabel",Name="Label",Text="Label",TextXAlignment="Right",TextYAlignment="Bottom",Size=[150,70,0],BorderSizePixel=0};
        var button=new SceneNode {Type="TextButton",Name="Button",Text="Button",TextXAlignment="Left",TextYAlignment="Top",Position=[0,80,0],Size=[150,70,0],BorderSizePixel=0};
        var box=new SceneNode {Type="TextBox",Name="Box",Text="",PlaceholderText="Hint",TextXAlignment="Right",TextYAlignment="Bottom",Position=[0,160,0],Size=[150,70,0],BorderSizePixel=0};
        var stroke=new SceneNode {Type="TextLabel",Name="Stroke",Text="Stroke",TextXAlignment="Right",TextYAlignment="Bottom",Position=[160,0,0],Size=[150,70,0],BorderSizePixel=0};
        stroke.Children.Add(new SceneNode {Type="UIStroke",StrokeApplyMode="Contextual",Enabled=true});
        label.Children.Add(new SceneNode {Type="UIShadow",ShadowMode="Text",Enabled=true});
        scene.Gui.Children[0].Children.AddRange([label,button,box,stroke]);
        var viewport=GuiRenderService.Render(scene,true,340,260);
        viewport.Measure(new Size(340,260));
        viewport.Arrange(new Rect(0,0,340,260));
        viewport.UpdateLayout();
        var pending=new Stack<DependencyObject>();
        pending.Push(viewport);
        var labels=new List<TextBlock>();
        Button? nativeButton=null;
        TextBox? nativeBox=null;
        while(pending.TryPop(out var visual))
        {
            if(visual is TextBlock block && block.Text is "Label" or "Hint")labels.Add(block);
            if(visual is Button item)nativeButton=item;
            if(visual is TextBox input)nativeBox=input;
            for(int i=0;i<VisualTreeHelper.GetChildrenCount(visual);i++)pending.Push(VisualTreeHelper.GetChild(visual,i));
        }
        if(labels.Count(block=>block.Text=="Label")!=2 || labels.Count(block=>block.Text=="Hint")!=1
            || labels.Any(block=>block.TextAlignment!=TextAlignment.Right||block.VerticalAlignment!=VerticalAlignment.Bottom))
            throw new Exception("Native text/shadow/placeholder alignment mismatch.");
        if(nativeButton?.Content is not TextBlock buttonText || buttonText.TextAlignment!=TextAlignment.Left
            || nativeButton.VerticalContentAlignment!=VerticalAlignment.Top || nativeButton.HorizontalContentAlignment!=HorizontalAlignment.Stretch)
            throw new Exception("Native button text alignment mismatch.");
        if(nativeBox?.TextAlignment!=TextAlignment.Right || nativeBox.VerticalContentAlignment!=VerticalAlignment.Bottom)
            throw new Exception("Native editable text alignment mismatch.");
        foreach(var target in new[]{label,button,stroke})
        {
            var metrics=GuiRenderService.GetGuiTextMetrics(viewport,target);
            if(metrics.Width<=0 || metrics.Height<=0 || !metrics.Fits)throw new Exception("Text bounds lost: "+target.Name);
        }
        Console.WriteLine("LOCAL_TEXT_ALIGNMENT_VISUAL_OK");
    }
}

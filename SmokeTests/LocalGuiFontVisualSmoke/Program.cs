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
        var label=new SceneNode {Type="TextLabel",Name="Label",Text="Label",GuiFontFace=new LocalFontFaceData {Family="rbxasset://fonts/families/Inconsolata.json"},Size=[160,70,0],BorderSizePixel=0};
        var button=new SceneNode {Type="TextButton",Name="Button",Text="Button",GuiFontFace=new LocalFontFaceData {Family="rbxasset://fonts/families/FredokaOne.json"},Position=[0,80,0],Size=[160,70,0],BorderSizePixel=0};
        var box=new SceneNode {Type="TextBox",Name="Box",Text="",PlaceholderText="Hint",GuiFontFace=new LocalFontFaceData {Family="rbxasset://fonts/families/RobotoMono.json",Weight="Bold",Style="Italic"},Position=[0,160,0],Size=[160,70,0],BorderSizePixel=0};
        var stroke=new SceneNode {Type="TextLabel",Name="Stroke",Text="Stroke",GuiFontFace=new LocalFontFaceData {Family="rbxasset://fonts/families/Arimo.json",Weight="Bold"},Position=[170,0,0],Size=[160,70,0],BorderSizePixel=0};
        stroke.Children.Add(new SceneNode {Type="UIStroke",StrokeApplyMode="Contextual",Enabled=true});
        label.Children.Add(new SceneNode {Type="UIShadow",ShadowMode="Text",Enabled=true});
        scene.Gui.Children[0].Children.AddRange([label,button,box,stroke]);
        var viewport=GuiRenderService.Render(scene,true,350,260);
        viewport.Measure(new Size(350,260));
        viewport.Arrange(new Rect(0,0,350,260));
        viewport.UpdateLayout();
        var pending=new Stack<DependencyObject>();
        pending.Push(viewport);
        var labels=new List<TextBlock>();
        Button? nativeButton=null;
        TextBox? nativeBox=null;
        TextBlock? strokeProbe=null;
        while(pending.TryPop(out var visual))
        {
            if(visual is TextBlock block && block.Text is "Label" or "Hint")labels.Add(block);
            if(visual is Button item)nativeButton=item;
            if(visual is TextBox input)nativeBox=input;
            if(visual.GetType().Name=="StrokeTextVisual")
                strokeProbe=visual.GetType().GetMethod("CreateMeasurementProbe")?.Invoke(visual,null) as TextBlock;
            for(int i=0;i<VisualTreeHelper.GetChildrenCount(visual);i++)pending.Push(VisualTreeHelper.GetChild(visual,i));
        }
        if(labels.Count(block=>block.Text=="Label")!=2 || labels.Count(block=>block.Text=="Hint")!=1
            || labels.Any(block=>block.FontFamily.Source!="Consolas"))
            throw new Exception("Native text/shadow/placeholder family mismatch.");
        if(nativeButton?.FontFamily.Source!="Comic Sans MS"
            || nativeButton.Content is TextBlock buttonText && buttonText.FontFamily.Source!="Comic Sans MS")
            throw new Exception("Native button font mismatch.");
        if(nativeBox?.FontFamily.Source!="Consolas" || nativeBox.FontWeight!=FontWeights.Bold || nativeBox.FontStyle!=FontStyles.Italic)
            throw new Exception("Native editable font mismatch.");
        if(strokeProbe?.FontFamily.Source!="Arial" || strokeProbe.FontWeight!=FontWeights.Bold)
            throw new Exception("Outlined text measurement font mismatch.");
        foreach(var target in new[]{label,button,stroke})
        {
            var metrics=GuiRenderService.GetGuiTextMetrics(viewport,target);
            if(metrics.Width<=0 || metrics.Height<=0 || !metrics.Fits)throw new Exception("Text bounds lost: "+target.Name);
        }
        Console.WriteLine("LOCAL_GUI_FONT_VISUAL_OK");
    }
}

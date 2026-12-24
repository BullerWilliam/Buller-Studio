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
        var label=new SceneNode {Type="TextLabel",Name="Label",Text="123 שלום",GuiTextDirection="Auto",Size=[120,45,0],BorderSizePixel=0};
        label.Children.Add(new SceneNode {Type="UIShadow",ShadowMode="Text",Enabled=true});
        var button=new SceneNode {Type="TextButton",Name="Button",Text="مرحبا",GuiTextDirection="LeftToRight",Size=[120,45,0],Position=[0,50,0],BorderSizePixel=0};
        var box=new SceneNode {Type="TextBox",Name="Box",Text="",PlaceholderText="مرحبا",GuiTextDirection="Auto",Size=[120,45,0],Position=[130,0,0],BorderSizePixel=0};
        var stroke=new SceneNode {Type="TextLabel",Name="Stroke",Text="abc",GuiTextDirection="RightToLeft",Size=[120,45,0],Position=[130,50,0],BorderSizePixel=0,GuiTextStrokeTransparency=0};
        scene.Gui.Children[0].Children.AddRange([label,button,box,stroke]);
        var viewport=GuiRenderService.Render(scene,true,270,120,textChanged:(node,text)=>node.Text=text);
        viewport.Measure(new Size(270,120));
        viewport.Arrange(new Rect(0,0,270,120));
        viewport.UpdateLayout();
        var pending=new Stack<DependencyObject>();
        pending.Push(viewport);
        var labelBlocks=new List<TextBlock>();
        Button? nativeButton=null;
        TextBox? nativeBox=null;
        TextBlock? hint=null;
        TextBlock? strokeProbe=null;
        while(pending.TryPop(out var visual))
        {
            if(visual is TextBlock block && block.Text==label.Text)labelBlocks.Add(block);
            if(visual is Button item)nativeButton=item;
            if(visual is TextBox input && input.Tag==box)nativeBox=input;
            if(visual is TextBlock hintBlock && hintBlock.Text==box.PlaceholderText && hintBlock.IsHitTestVisible==false)hint=hintBlock;
            if(visual.GetType().Name=="StrokeTextVisual")strokeProbe=visual.GetType().GetMethod("CreateMeasurementProbe",BindingFlags.Instance|BindingFlags.Public)?.Invoke(visual,null) as TextBlock;
            for(int i=0;i<VisualTreeHelper.GetChildrenCount(visual);i++)pending.Push(VisualTreeHelper.GetChild(visual,i));
        }
        if(labelBlocks.Count!=2||labelBlocks.Any(x=>x.FlowDirection!=FlowDirection.RightToLeft))throw new Exception("Label/shadow RTL direction missing.");
        if(nativeButton?.Content is not TextBlock buttonText||buttonText.FlowDirection!=FlowDirection.LeftToRight)throw new Exception("Explicit button direction missing.");
        if(nativeBox?.FlowDirection!=FlowDirection.RightToLeft||hint?.FlowDirection!=FlowDirection.RightToLeft)throw new Exception("Initial placeholder direction mismatch.");
        if(strokeProbe?.FlowDirection!=FlowDirection.RightToLeft)throw new Exception("Outlined text direction missing from measurement.");
        nativeBox.Text="Hello";
        if(nativeBox.FlowDirection!=FlowDirection.LeftToRight||hint.Visibility!=Visibility.Collapsed)throw new Exception("Native text direction was not updated.");
        nativeBox.Text="שלום";
        if(nativeBox.FlowDirection!=FlowDirection.RightToLeft)throw new Exception("Native text direction did not return to RTL.");
        Console.WriteLine("LOCAL_TEXT_DIRECTION_VISUAL_OK");
    }
}

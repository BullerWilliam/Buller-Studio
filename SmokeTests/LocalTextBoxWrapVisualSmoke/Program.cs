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
        var wrapped=new SceneNode {Type="TextBox",Name="Wrapped",Text="a long test string that should wrap over multiple lines",TextSize=14,TextWrapped=true,MultiLine=false,Size=[90,100,0],BorderSizePixel=0};
        var multiline=new SceneNode {Type="TextBox",Name="Multiline",Text=wrapped.Text,TextSize=14,TextWrapped=false,MultiLine=true,Size=[90,100,0],Position=[100,0,0],BorderSizePixel=0};
        var scaled=new SceneNode {Type="TextBox",Name="Scaled",Text="",PlaceholderText="Hint that should wrap",TextScaled=true,Size=[90,100,0],Position=[200,0,0],BorderSizePixel=0};
        scene.Gui.Children[0].Children.AddRange([wrapped,multiline,scaled]);
        var viewport=GuiRenderService.Render(scene,true,320,120);
        viewport.Measure(new Size(320,120));
        viewport.Arrange(new Rect(0,0,320,120));
        viewport.UpdateLayout();
        var pending=new Stack<DependencyObject>();
        pending.Push(viewport);
        var inputs=new Dictionary<string,TextBox>();
        TextBlock? hint=null;
        while(pending.TryPop(out var visual))
        {
            if(visual is TextBox input && input.Tag is SceneNode owner)inputs.Add(owner.Name,input);
            if(visual is TextBlock block && block.Text==scaled.PlaceholderText)hint=block;
            for(int i=0;i<VisualTreeHelper.GetChildrenCount(visual);i++)pending.Push(VisualTreeHelper.GetChild(visual,i));
        }
        if(inputs["Wrapped"].TextWrapping!=TextWrapping.Wrap || inputs["Wrapped"].AcceptsReturn)throw new Exception("Wrapping should not enable Return.");
        if(inputs["Multiline"].TextWrapping!=TextWrapping.NoWrap || !inputs["Multiline"].AcceptsReturn)throw new Exception("Newline entry should not force wrapping.");
        if(inputs["Scaled"].TextWrapping!=TextWrapping.Wrap || hint?.TextWrapping!=TextWrapping.Wrap)throw new Exception("Scaled text and placeholder should wrap.");
        var wrapMetrics=GuiRenderService.GetGuiTextMetrics(viewport,wrapped);
        var lineMetrics=GuiRenderService.GetGuiTextMetrics(viewport,multiline);
        if(wrapMetrics.Height<=lineMetrics.Height || wrapMetrics.Width>=lineMetrics.Width)throw new Exception("Native text measurement did not reflect wrapping.");
        Console.WriteLine("LOCAL_TEXTBOX_WRAP_VISUAL_OK");
    }
}

using BullerStudio.Models;
using BullerStudio.Services;
using System.Windows;

internal static class Program
{
    [STAThread]
    public static void Main()
    {
        var scene = new GameProject();
        var screen = scene.Gui.Children[0];
        var small = new SceneNode {Type="TextLabel",Name="Small",Text="Hi",Position=[0,0,0],Size=[110,45,0],TextSize=16,BorderSizePixel=0};
        var scaled = new SceneNode {Type="TextLabel",Name="Scaled",Text="Hi",Position=[120,0,0],Size=[110,45,0],TextSize=16,BorderSizePixel=0};
        scaled.Children.Add(new SceneNode {Type="UIScale",Name="Scale",Scale=2});
        var overflow = new SceneNode {Type="TextLabel",Name="Overflow",Text="A very long line of text",Position=[0,90,0],Size=[30,25,0],TextSize=18,BorderSizePixel=0};
        var wrap = new SceneNode {Type="TextLabel",Name="Wrap",Text=overflow.Text,Position=[40,90,0],Size=[30,25,0],TextSize=18,TextWrapped=true,BorderSizePixel=0};
        var button = new SceneNode {Type="TextButton",Name="Button",Text="OK",Position=[0,140,0],Size=[90,45,0],TextSize=16,BorderSizePixel=0};
        var input = new SceneNode {Type="TextBox",Name="Input",Text="Hello",Position=[100,140,0],Size=[120,45,0],TextSize=16,BorderSizePixel=0};
        screen.Children.AddRange([small,scaled,overflow,wrap,button,input]);
        var viewport=GuiRenderService.Render(scene,true,400,300);
        viewport.Measure(new Size(400,300));
        viewport.Arrange(new Rect(0,0,400,300));
        viewport.UpdateLayout();
        var a=GuiRenderService.GetGuiTextMetrics(viewport,small);
        var b=GuiRenderService.GetGuiTextMetrics(viewport,scaled);
        var c=GuiRenderService.GetGuiTextMetrics(viewport,overflow);
        var d=GuiRenderService.GetGuiTextMetrics(viewport,wrap);
        var e=GuiRenderService.GetGuiTextMetrics(viewport,button);
        var f=GuiRenderService.GetGuiTextMetrics(viewport,input);
        if(!a.Fits || a.Width<=0 || a.Height<=0 || !b.Fits || Math.Abs(b.Width-2*a.Width)>.001 || Math.Abs(b.Height-2*a.Height)>.001)
            throw new Exception("Rendered text scale/fit mismatch.");
        if(c.Fits || c.Width<=30 || d.Fits || d.Height<=25 || d.Width>30.5) throw new Exception("Rendered text overflow/wrapping mismatch.");
        if(!e.Fits || e.Width<=0 || !f.Fits || f.Width<=0) throw new Exception("Rendered button or input font metrics mismatch.");
        Console.WriteLine("LOCAL_GUI_VISUAL_TEXT_METRICS_OK");
    }
}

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
        var scene=new GameProject();var panel=new SceneNode {Type="Frame",Name="Panel",Size=[100,80,0],Position=[10,10,0],BorderSizePixel=0,ClipsDescendants=true};
        var a=new SceneNode {Type="TextButton",Name="A",Size=[30,20,0],Position=[5,5,0],BorderSizePixel=0};
        var b=new SceneNode {Type="ImageButton",Name="B",Size=[30,20,0],Position=[60,5,0],BorderSizePixel=0};
        var partial=new SceneNode {Type="TextButton",Name="Partial",Size=[40,20,0],Position=[85,40,0],BorderSizePixel=0};
        var outside=new SceneNode {Type="TextButton",Name="Outside",Size=[20,20,0],Position=[110,5,0],BorderSizePixel=0};
        var hidden=new SceneNode {Type="TextButton",Name="Hidden",Size=[20,20,0],Visible=false,BorderSizePixel=0};
        panel.Children.AddRange([a,b,partial,outside,hidden]);scene.Gui.Children[0].Children.Add(panel);
        var view=GuiRenderService.Render(scene,true,180,120);view.Measure(new Size(180,120));view.Arrange(new Rect(0,0,180,120));view.UpdateLayout();
        var candidates=GuiRenderService.ReadLocalGuiSelectionCandidates(view);
        var first=candidates.Single(x=>ReferenceEquals(x.Node,a));var second=candidates.Single(x=>ReferenceEquals(x.Node,b));var clipped=candidates.Single(x=>ReferenceEquals(x.Node,partial));
        if(candidates.Any(item=>ReferenceEquals(item.Node,outside)||ReferenceEquals(item.Node,hidden))||Math.Abs(clipped.Width-15)>.001||Math.Abs(first.X-15)>.001||Math.Abs(second.X-70)>.001)throw new Exception("Rendered selection clipping/geometry mismatch.");
        if(!ReferenceEquals(LocalGuiSelectionCandidate.Directional(first,candidates,"Right")?.Node,b))throw new Exception("Actual rendered directional navigation mismatch.");
        a.GuiDirectionLinks=new() {["NextSelectionRight"]=partial.Id};
        if(!ReferenceEquals(LocalGuiSelectionCandidate.Directional(first,candidates,"Right")?.Node,partial))throw new Exception("Explicit link did not override actual nearest geometry.");
        a.GuiDirectionLinks["NextSelectionRight"]=outside.Id;
        if(LocalGuiSelectionCandidate.Directional(first,candidates,"Right") is not null)throw new Exception("Clipped-out target selected.");
        a.GuiDirectionLinks["NextSelectionRight"]=string.Empty;
        if(LocalGuiSelectionCandidate.Directional(first,candidates,"Right") is not null)throw new Exception("Explicit nil link did not block navigation.");
        a.GuiDirectionLinks.Clear();
        if(!ReferenceEquals(LocalGuiSelectionCandidate.Directional(first,candidates,"Right")?.Node,b))throw new Exception("Auto direction did not restore geometry.");
        GuiRenderService.UpdateLocalGuiSelectionAdorner(view,second);view.UpdateLayout();
        var overlay=view.Children.OfType<Border>().Single(x=>Equals(x.Tag,"LocalGuiSelectionAdorner"));
        if(overlay.IsHitTestVisible||Canvas.GetLeft(overlay)!=70||Canvas.GetTop(overlay)!=15||overlay.Width!=30||overlay.Height!=20||Panel.GetZIndex(overlay)!=int.MaxValue)throw new Exception("Selection outline mismatch.");
        GuiRenderService.UpdateLocalGuiSelectionAdorner(view,first);
        if(view.Children.OfType<Border>().Count(x=>Equals(x.Tag,"LocalGuiSelectionAdorner"))!=1||Canvas.GetLeft(overlay)!=15)throw new Exception("Selection outline not reused.");
        GuiRenderService.UpdateLocalGuiSelectionAdorner(view,null);
        if(view.Children.Contains(overlay))throw new Exception("Deselection left a visual outline.");
        Console.WriteLine("LOCAL_GUI_DIRECTION_LINKS_VISUAL_OK");
    }
}

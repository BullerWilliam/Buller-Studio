using BullerStudio.Models;
using BullerStudio.Services;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

internal static class Program
{
    [STAThread]
    public static void Main()
    {
        var scene=new GameProject();
        var scroll=new SceneNode {Type="ScrollingFrame",Name="Scroll",Size=[150,120,0],CanvasSize=[400,350],ScrollingDirection="XY",BorderSizePixel=0,ScrollBarThickness=14,ScrollBarImageTransparency=.75f};
        scene.Gui.Children[0].Children.Add(scroll);
        var viewport=GuiRenderService.Render(scene,true,320,240);
        viewport.Measure(new Size(320,240));
        viewport.Arrange(new Rect(0,0,320,240));
        viewport.UpdateLayout();
        var pending=new Stack<DependencyObject>();
        pending.Push(viewport);
        var bars=new List<ScrollBar>();
        ScrollViewer? viewer=null;
        while(pending.TryPop(out var visual))
        {
            if(visual is ScrollBar bar)bars.Add(bar);
            if(visual is ScrollViewer candidate && candidate.Tag==scroll)viewer=candidate;
            for(int i=0;i<VisualTreeHelper.GetChildrenCount(visual);i++)pending.Push(VisualTreeHelper.GetChild(visual,i));
        }
        var vertical=bars.Single(x=>x.Orientation==Orientation.Vertical);
        var horizontal=bars.Single(x=>x.Orientation==Orientation.Horizontal);
        if(vertical.Opacity!=.25 || horizontal.Opacity!=.25)throw new Exception("Native scroll bar opacity mismatch.");
        if(Math.Abs(vertical.ActualWidth-14)>.01 || vertical.ActualHeight<=14 || Math.Abs(horizontal.ActualHeight-14)>.01 || horizontal.ActualWidth<=14)
            throw new Exception("Native horizontal/vertical thickness mismatch.");
        if(viewer is null)throw new Exception("ScrollViewer missing.");
        viewer.ScrollToHorizontalOffset(70);
        viewer.ScrollToVerticalOffset(50);
        viewer.UpdateLayout();
        if(Math.Abs(viewer.HorizontalOffset-70)>.01 || Math.Abs(viewer.VerticalOffset-50)>.01)throw new Exception("Native scrolling lost.");
        Console.WriteLine("LOCAL_SCROLLBAR_TRANSPARENCY_VISUAL_OK");
    }
}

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
        var scroll=new SceneNode {Type="ScrollingFrame",Name="Scroll",Size=[150,120,0],CanvasSize=[400,350],ScrollingDirection="XY",BorderSizePixel=0,ScrollBarThickness=14,ScrollBarImageColor3="#AA2255",ScrollBarImageTransparency=.5f};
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
        foreach(var bar in bars)
        {
            if(bar.Opacity!=.5||bar.Template.FindName("PART_Track",bar) is not Track track)throw new Exception("Tinted native track missing.");
            track.Thumb.ApplyTemplate();
            if(track.Thumb.Template.FindName("ThumbSurface",track.Thumb) is not Border {Background:SolidColorBrush fill}||fill.Color!=Color.FromRgb(170,34,85))
                throw new Exception("Actual thumb color mismatch.");
            if(track.Orientation!=bar.Orientation||track.IsDirectionReversed!=(bar.Orientation==Orientation.Vertical))
                throw new Exception("Native scroll direction mismatch.");
            var decrease=bar.Orientation==Orientation.Vertical?ScrollBar.PageUpCommand:ScrollBar.PageLeftCommand;
            var increase=bar.Orientation==Orientation.Vertical?ScrollBar.PageDownCommand:ScrollBar.PageRightCommand;
            if(track.DecreaseRepeatButton.Command!=decrease||track.IncreaseRepeatButton.Command!=increase)throw new Exception("Native page-scroll commands missing.");
        }
        if(bars.Count!=2||viewer is null)throw new Exception("Expected two native scroll bars.");
        viewer.ScrollToHorizontalOffset(70);
        viewer.ScrollToVerticalOffset(50);
        viewer.UpdateLayout();
        if(Math.Abs(viewer.HorizontalOffset-70)>.01||Math.Abs(viewer.VerticalOffset-50)>.01)throw new Exception("Native scrolling lost.");
        Console.WriteLine("LOCAL_SCROLLBAR_COLOR_VISUAL_OK");
    }
}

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
        var left=new SceneNode {Type="ScrollingFrame",Name="Left",Size=[150,120,0],CanvasSize=[400,350],ScrollingDirection="XY",
            BorderSizePixel=0,ScrollBarThickness=14,ScrollBarImageColor3="#AA2255",VerticalScrollBarPosition="Left",VerticalScrollBarInset="ScrollBar",HorizontalScrollBarInset="ScrollBar"};
        var right=new SceneNode {Type="ScrollingFrame",Name="Right",Size=[150,120,0],Position=[160,0,0],CanvasSize=[400,350],
            ScrollingDirection="XY",BorderSizePixel=0,ScrollBarThickness=14,VerticalScrollBarInset="ScrollBar",HorizontalScrollBarInset="ScrollBar"};
        scene.Gui.Children[0].Children.AddRange([left,right]);
        var viewport=GuiRenderService.Render(scene,true,320,240);
        viewport.Measure(new Size(320,240));viewport.Arrange(new Rect(0,0,320,240));viewport.UpdateLayout();
        var pending=new Stack<DependencyObject>();pending.Push(viewport);
        var viewers=new Dictionary<SceneNode,ScrollViewer>();
        while(pending.TryPop(out var visual))
        {
            if(visual is ScrollViewer viewer&&viewer.Tag is SceneNode node)viewers[node]=viewer;
            for(int i=0;i<VisualTreeHelper.GetChildrenCount(visual);i++)pending.Push(VisualTreeHelper.GetChild(visual,i));
        }
        foreach(var node in new[]{left,right})
        {
            var viewer=viewers[node];
            var content=(ScrollContentPresenter)viewer.Template.FindName("PART_ScrollContentPresenter",viewer);
            var vertical=(ScrollBar)viewer.Template.FindName("PART_VerticalScrollBar",viewer);
            var horizontal=(ScrollBar)viewer.Template.FindName("PART_HorizontalScrollBar",viewer);
            var origin=content.TransformToAncestor(viewer).Transform(new Point(0,0));
            var v=vertical.TransformToAncestor(viewer).Transform(new Point(0,0));
            var h=horizontal.TransformToAncestor(viewer).Transform(new Point(0,0));
            if(vertical.Visibility!=Visibility.Visible||horizontal.Visibility!=Visibility.Visible||Math.Abs(vertical.ActualWidth-14)>.01||
                Math.Abs(horizontal.ActualHeight-14)>.01||Math.Abs(h.X-origin.X)>.01||h.Y<origin.Y+content.ActualHeight-.1)
                throw new Exception("Native scroll bar geometry mismatch.");
            if(node==left ? v.X>=origin.X : v.X<=origin.X)throw new Exception("Vertical scroll bar side mismatch.");
            if(viewer.FlowDirection!=FlowDirection.LeftToRight)throw new Exception("Scroll content reversed.");
            viewer.ScrollToHorizontalOffset(70);viewer.ScrollToVerticalOffset(50);viewer.UpdateLayout();
            if(Math.Abs(viewer.HorizontalOffset-70)>.01||Math.Abs(viewer.VerticalOffset-50)>.01||
                Math.Abs(horizontal.Value-70)>.01||Math.Abs(vertical.Value-50)>.01)
                throw new Exception("Native scrolling or thumb state lost.");
        }
        Console.WriteLine("LOCAL_SCROLLBAR_POSITION_VISUAL_OK");
    }
}

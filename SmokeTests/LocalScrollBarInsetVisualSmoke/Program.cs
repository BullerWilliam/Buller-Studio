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
        var scene=new GameProject();var overlay=new SceneNode {Type="ScrollingFrame",Name="Overlay",Size=[120,100,0],CanvasSize=[300,250],ScrollingDirection="XY",BorderSizePixel=0,ScrollBarThickness=12};
        var inset=new SceneNode {Type="ScrollingFrame",Name="Inset",Size=[120,100,0],Position=[130,0,0],CanvasSize=[300,250],ScrollingDirection="XY",BorderSizePixel=0,ScrollBarThickness=12,VerticalScrollBarInset="ScrollBar",HorizontalScrollBarInset="ScrollBar",VerticalScrollBarPosition="Left"};
        var always=new SceneNode {Type="ScrollingFrame",Name="Always",Size=[120,100,0],Position=[0,110,0],CanvasSize=[120,100],ScrollingDirection="XY",BorderSizePixel=0,ScrollBarThickness=12,VerticalScrollBarInset="Always",HorizontalScrollBarInset="Always"};
        var conditional=new SceneNode {Type="ScrollingFrame",Name="Conditional",Size=[120,100,0],Position=[130,110,0],CanvasSize=[120,100],ScrollingDirection="XY",BorderSizePixel=0,ScrollBarThickness=12,VerticalScrollBarInset="ScrollBar",HorizontalScrollBarInset="ScrollBar"};
        scene.Gui.Children[0].Children.AddRange([overlay,inset,always,conditional]);
        var view=GuiRenderService.Render(scene,true,270,220);view.Measure(new Size(270,220));view.Arrange(new Rect(0,0,270,220));view.UpdateLayout();
        var pending=new Stack<DependencyObject>();pending.Push(view);var viewers=new Dictionary<SceneNode,ScrollViewer>();
        while(pending.TryPop(out var item))
        {
            if(item is ScrollViewer viewer&&viewer.Tag is SceneNode node)viewers[node]=viewer;
            for(int i=0;i<VisualTreeHelper.GetChildrenCount(item);i++)pending.Push(VisualTreeHelper.GetChild(item,i));
        }
        void Near(double a,double b){if(Math.Abs(a-b)>.1)throw new Exception($"Scroll geometry mismatch: {a} != {b}");}
        void Check(SceneNode node,double w,double h,double cw,double ch,double left,bool showBars)
        {
            var viewer=viewers[node];var content=(ScrollContentPresenter)viewer.Template.FindName("PART_ScrollContentPresenter",viewer);
            var vertical=(ScrollBar)viewer.Template.FindName("PART_VerticalScrollBar",viewer);var horizontal=(ScrollBar)viewer.Template.FindName("PART_HorizontalScrollBar",viewer);
            Near(viewer.ViewportWidth,w);Near(viewer.ViewportHeight,h);Near(viewer.ExtentWidth,cw);Near(viewer.ExtentHeight,ch);
            Near(content.TransformToAncestor(viewer).Transform(new Point(0,0)).X,left);
            if((vertical.Visibility==Visibility.Visible)!=showBars||(horizontal.Visibility==Visibility.Visible)!=showBars)throw new Exception("Computed scroll visibility mismatch.");
            if(showBars)
            {
                var v=vertical.TransformToAncestor(viewer).Transform(new Point(0,0));var hOrigin=horizontal.TransformToAncestor(viewer).Transform(new Point(0,0));
                Near(v.X,node.VerticalScrollBarPosition=="Left"?0:108);Near(hOrigin.Y,88);Near(vertical.ActualWidth,12);Near(horizontal.ActualHeight,12);
                viewer.ScrollToHorizontalOffset(70);viewer.ScrollToVerticalOffset(50);viewer.UpdateLayout();Near(viewer.HorizontalOffset,70);Near(viewer.VerticalOffset,50);Near(horizontal.Value,70);Near(vertical.Value,50);
            }
        }
        Check(overlay,120,100,300,250,0,true);Check(inset,108,88,288,238,12,true);Check(always,108,88,108,88,0,false);Check(conditional,120,100,120,100,0,false);
        Console.WriteLine("LOCAL_SCROLLBAR_INSET_VISUAL_OK");
    }
}

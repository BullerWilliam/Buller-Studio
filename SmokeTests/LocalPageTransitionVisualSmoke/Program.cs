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
        var parent=new SceneNode{Type="Frame",Name="Container",Size=[200,100,0],ClipsDescendants=true};
        var layout=new SceneNode{Type="UIPageLayout",Name="Layout",CurrentPageIndex=2,LocalPageTransitionActive=true,LocalPageTransitionProgress=.25f,EasingStyle="Linear",LocalPageTransitionDirection=1};
        var first=new SceneNode{Type="Frame",Name="First",LayoutOrder=1,Size=[200,100,0]};
        var second=new SceneNode{Type="Frame",Name="Second",LayoutOrder=2,Size=[200,100,0]};
        parent.Children.AddRange([layout,first,second]);scene.Gui.Children[0].Children.Add(parent);
        layout.LocalPageTransitionFromId=first.Id;layout.LocalPageTransitionToId=second.Id;
        layout.LocalPageTransitionFromIndex=1;layout.LocalPageTransitionToIndex=2;
        Dictionary<string,Point> Render()
        {
            var canvas=GuiRenderService.Render(scene,true,220,120);
            canvas.Measure(new Size(220,120));canvas.Arrange(new Rect(0,0,220,120));canvas.UpdateLayout();
            var items=new Dictionary<string,Point>();var pending=new Stack<DependencyObject>();pending.Push(canvas);
            while(pending.TryPop(out var visual))
            {
                if(visual is FrameworkElement element&&element.Tag is SceneNode tagged&&(tagged.Id==first.Id||tagged.Id==second.Id)
                    && VisualTreeHelper.GetParent(element) is Canvas)
                    items[tagged.Id]=new Point(Canvas.GetLeft(element),Canvas.GetTop(element));
                for(int i=0;i<VisualTreeHelper.GetChildrenCount(visual);i++)pending.Push(VisualTreeHelper.GetChild(visual,i));
            }
            return items;
        }
        static void Near(double a,double b) { if(Math.Abs(a-b)>.01)throw new Exception($"Expected {b}, got {a}"); }
        var horizontal=Render();Near(horizontal[first.Id].X,-50);Near(horizontal[second.Id].X,150);
        layout.EasingStyle="Quad";layout.EasingDirection="In";var eased=Render();Near(eased[first.Id].X,-12.5);Near(eased[second.Id].X,187.5);
        layout.EasingStyle="Linear";layout.FillDirection="Vertical";var vertical=Render();Near(vertical[first.Id].Y,-25);Near(vertical[second.Id].Y,75);
        layout.LocalPageTransitionActive=false;var final=Render();
        if(final.Count!=1||!final.ContainsKey(second.Id))throw new Exception("outgoing page retained at finish");
        Console.WriteLine("LOCAL_PAGE_TRANSITION_VISUAL_OK");
    }
}

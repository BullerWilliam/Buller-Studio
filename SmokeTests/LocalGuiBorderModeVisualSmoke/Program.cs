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
        var outline=new SceneNode {Type="Frame",Name="Outline",GuiBorderMode="Outline",BorderSizePixel=6,Size=[100,60,0],Position=[20,20,0],BorderColor3="#AA2255",BackgroundTransparency=.5f};
        var middle=new SceneNode {Type="Frame",Name="Middle",GuiBorderMode="Middle",BorderSizePixel=6,Size=[100,60,0],Position=[150,20,0]};
        var inset=new SceneNode {Type="Frame",Name="Inset",GuiBorderMode="Inset",BorderSizePixel=6,Size=[100,60,0],Position=[280,20,0]};
        var child=new SceneNode {Type="Frame",Name="Child",BorderSizePixel=0,Size=[20,20,0],Position=[10,10,0]};
        inset.Children.Add(child);
        var overridden=new SceneNode {Type="Frame",Name="Override",BorderSizePixel=6,Size=[100,60,0],Position=[20,110,0]};
        overridden.Children.Add(new SceneNode {Type="UIStroke",Enabled=true,StrokeThickness=2,StrokeApplyMode="Border"});
        var transparent=new SceneNode {Type="Frame",Name="Transparent",BorderSizePixel=6,Size=[100,60,0],Position=[150,110,0],BackgroundTransparency=1};
        scene.Gui.Children[0].Children.AddRange([outline,middle,inset,overridden,transparent]);
        var viewport=GuiRenderService.Render(scene,true,410,190);
        viewport.Measure(new Size(410,190));
        viewport.Arrange(new Rect(0,0,410,190));
        viewport.UpdateLayout();
        var pending=new Stack<DependencyObject>();
        pending.Push(viewport);
        var overlays=new Dictionary<string,Border>();
        while(pending.TryPop(out var visual))
        {
            if(visual is Border {Tag:"LocalLegacyGuiBorder"} bar)
            {
                for(DependencyObject? p=VisualTreeHelper.GetParent(bar);p is not null;p=VisualTreeHelper.GetParent(p))
                    if(p is Border {Tag:SceneNode owner}){overlays.Add(owner.Name,bar);break;}
            }
            for(int i=0;i<VisualTreeHelper.GetChildrenCount(visual);i++)pending.Push(VisualTreeHelper.GetChild(visual,i));
        }
        void Check(string name,double x,double y,double w,double h)
        {
            var bar=overlays[name];
            var pt=bar.TransformToAncestor(viewport).Transform(new Point(0,0));
            if(Math.Abs(pt.X-x)>.01||Math.Abs(pt.Y-y)>.01||Math.Abs(bar.ActualWidth-w)>.01||Math.Abs(bar.ActualHeight-h)>.01||bar.BorderThickness.Left!=6||bar.IsHitTestVisible)
                throw new Exception("Actual legacy border placement mismatch: "+name);
        }
        Check("Outline",14,14,112,72);
        Check("Middle",147,17,106,66);
        Check("Inset",280,20,100,60);
        if(overlays.Count!=3||overlays["Outline"].BorderBrush is not SolidColorBrush brush||brush.Color!=Color.FromArgb(128,170,34,85))
            throw new Exception("Border override/transparency mismatch.");
        var childGeometry=GuiRenderService.GetGuiAbsoluteGeometry(viewport,child);
        if(Math.Abs(childGeometry[0]-290)>.01||Math.Abs(childGeometry[1]-30)>.01)throw new Exception("Border displaced child layout.");
        Console.WriteLine("LOCAL_GUI_BORDER_MODE_VISUAL_OK");
    }
}

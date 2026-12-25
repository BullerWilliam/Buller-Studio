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
        var scroll = new SceneNode { Type="ScrollingFrame", Name="Scroll", Size=[200,60,0], ScrollingDirection="Y", ScrollingEnabled=true, AutomaticCanvasSize="Y", BorderSizePixel=0 };
        var table = new SceneNode { Type="UITableLayout", Name="Table", TableColumns=2, LayoutSpacing=5 };
        var row2 = new SceneNode { Type="Frame", Name="Row2", LayoutOrder=3, Size=[100,50,0], BorderSizePixel=0 };
        var row1b = new SceneNode { Type="Frame", Name="Row1B", LayoutOrder=2, Size=[100,20,0], BorderSizePixel=0 };
        var row1a = new SceneNode { Type="Frame", Name="Row1A", LayoutOrder=1, Size=[100,10,0], BorderSizePixel=0 };
        scroll.Children.AddRange([table,row2,row1b,row1a]);
        screen.Children.Add(scroll);
        var viewport = GuiRenderService.Render(scene,true,220,100);
        viewport.Measure(new Size(220,100));
        viewport.Arrange(new Rect(0,0,220,100));
        viewport.UpdateLayout();
        void Check(SceneNode target, params double[] expected)
        {
            var actual = GuiRenderService.GetGuiAbsoluteGeometry(viewport,target);
            if (actual.Zip(expected,(a,b)=>Math.Abs(a-b)).Any(delta=>delta>.01))
                throw new Exception(target.Name+": "+string.Join(",",actual));
        }
        Check(row1a,0,0,100,20);
        Check(row1b,100,0,100,20);
        Check(row2,0,25,100,50);
        var extent = GuiRenderService.GetGuiScrollGeometry(viewport,scroll);
        if (Math.Abs(extent[1]-75)>.01)
            throw new Exception("UITable automatic extent mismatch: "+string.Join(",",extent));
        Console.WriteLine("LOCAL_UI_TABLE_ROW_GEOMETRY_OK");
    }
}

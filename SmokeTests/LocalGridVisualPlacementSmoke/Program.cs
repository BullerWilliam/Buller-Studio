using BullerStudio.Models;
using BullerStudio.Services;
using System.Windows;

internal static class Program
{
    [STAThread]
    public static void Main()
    {
        var scene=new GameProject();
        var parent=new SceneNode {Type="Frame",Name="Parent",Size=[150,100,0],BorderSizePixel=0};
        var grid=new SceneNode {Type="UIGridLayout",Name="Grid",CellSize=[30,20],CellPadding=[5,5],FillDirectionMaxCells=3,FillDirection="Horizontal",
            GridStartCorner="BottomRight",HorizontalAlignment="Right",VerticalAlignment="Bottom",SortOrder="Name"};
        parent.Children.Add(grid);
        var items=new Dictionary<string,SceneNode>();
        foreach(var name in new[]{"E","B","D","C","A"})
        {
            var item=new SceneNode {Type="Frame",Name=name,BorderSizePixel=0};
            items.Add(name,item);
            parent.Children.Add(item);
        }
        scene.Gui.Children[0].Children.Add(parent);
        var viewport=GuiRenderService.Render(scene,true,300,200);
        viewport.Measure(new Size(300,200));
        viewport.Arrange(new Rect(0,0,300,200));
        viewport.UpdateLayout();
        void Check(string name,double x,double y)
        {
            var actual=GuiRenderService.GetGuiAbsoluteGeometry(viewport,items[name]);
            var expected=new[]{x,y,30d,20d};
            if(actual.Zip(expected,(a,b)=>Math.Abs(a-b)).Any(delta=>delta>.001))throw new Exception(name+": "+string.Join(",",actual));
        }
        Check("A",120,80);Check("B",85,80);Check("C",50,80);Check("D",120,55);Check("E",85,55);
        var geometry=GuiRenderService.GetGuiLayoutGeometry(viewport,grid);
        if(geometry.Zip(new[]{100d,45d,30d,20d,3d,2d},(a,b)=>Math.Abs(a-b)).Any(delta=>delta>.001))
            throw new Exception("Content metrics included alignment offset: "+string.Join(",",geometry));
        Console.WriteLine("LOCAL_GRID_VISUAL_PLACEMENT_OK");
    }
}

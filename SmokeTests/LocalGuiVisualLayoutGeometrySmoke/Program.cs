using BullerStudio.Models;
using BullerStudio.Services;
using System.Windows;

internal static class Program
{
    [STAThread]
    public static void Main()
    {
        var scene=new GameProject();
        var listParent=new SceneNode {Type="Frame",Name="ListParent",Size=[150,100,0],BorderSizePixel=0};
        var list=new SceneNode {Type="UIListLayout",Name="List",LayoutDirection="Vertical",LayoutSpacing=5,HorizontalAlignment="Center",VerticalAlignment="Bottom"};
        listParent.Children.AddRange([list,new SceneNode {Type="UIScale",Scale=2},
            new SceneNode {Type="Frame",Size=[30,20,0],BorderSizePixel=0},
            new SceneNode {Type="Frame",Size=[45,15,0],BorderSizePixel=0},
            new SceneNode {Type="Frame",Size=[200,200,0],Visible=false}]);
        var gridParent=new SceneNode {Type="Frame",Name="GridParent",Position=[310,0,0],Size=[150,100,0],BorderSizePixel=0};
        var grid=new SceneNode {Type="UIGridLayout",Name="Grid",CellSize=[30,20],CellPadding=[5,5],FillDirectionMaxCells=3,FillDirection="Horizontal"};
        gridParent.Children.Add(grid);
        for(int i=0;i<5;i++)gridParent.Children.Add(new SceneNode {Type="Frame",Name="Item"+i,BorderSizePixel=0});
        scene.Gui.Children[0].Children.AddRange([listParent,gridParent]);
        var viewport=GuiRenderService.Render(scene,true,500,300);
        viewport.Measure(new Size(500,300));
        viewport.Arrange(new Rect(0,0,500,300));
        viewport.UpdateLayout();
        void Check(SceneNode target,params double[] expected)
        {
            var actual=GuiRenderService.GetGuiLayoutGeometry(viewport,target);
            if(actual.Zip(expected,(a,b)=>Math.Abs(a-b)).Any(delta=>delta>.001))throw new Exception(target.Name+": "+string.Join(",",actual));
        }
        Check(list,90,80,0,0,0,0);
        Check(grid,100,45,30,20,3,2);
        Console.WriteLine("LOCAL_GUI_VISUAL_LAYOUT_GEOMETRY_OK");
    }
}

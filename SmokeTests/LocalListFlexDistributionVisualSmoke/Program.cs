using BullerStudio.Models;
using BullerStudio.Services;
using System.Windows;

internal static class Program
{
    [STAThread]
    public static void Main()
    {
        var scene=new GameProject();
        var container=new SceneNode {Type="Frame",Name="Container",Size=[120,100,0],BorderSizePixel=0};
        var layout=new SceneNode {Type="UIListLayout",Name="List",LayoutDirection="Horizontal",VerticalAlignment="Top",HorizontalAlignment="Left",HorizontalFlex="SpaceBetween",VerticalFlex="Fill"};
        var first=new SceneNode {Type="Frame",Name="First",Size=[20,20,0],LayoutOrder=1,BorderSizePixel=0};
        var second=new SceneNode {Type="Frame",Name="Second",Size=[30,30,0],LayoutOrder=2,BorderSizePixel=0};
        var last=new SceneNode {Type="Frame",Name="Last",Size=[10,10,0],LayoutOrder=3,BorderSizePixel=0};
        container.Children.AddRange([layout,first,second,last]);
        scene.Gui.Children[0].Children.Add(container);
        System.Windows.Controls.Canvas Render()
        {
            var viewport=GuiRenderService.Render(scene,true,180,120);
            viewport.Measure(new Size(180,120));
            viewport.Arrange(new Rect(0,0,180,120));
            viewport.UpdateLayout();
            return viewport;
        }
        var view=Render();
        void Check(SceneNode node,double x,double y,double w,double h)
        {
            var actual=GuiRenderService.GetGuiAbsoluteGeometry(view,node);
            if(actual.Take(4).Zip(new[]{x,y,w,h},(a,b)=>Math.Abs(a-b)).Any(delta=>delta>.01))throw new Exception(node.Name+" geometry "+string.Join(",",actual));
        }
        Check(first,0,0,20,100);
        Check(second,50,0,30,100);
        Check(last,110,0,10,100);
        layout.HorizontalFlex="Fill";
        layout.VerticalFlex="None";
        view=Render();
        Check(first,0,0,40,20);
        Check(second,40,0,40,30);
        Check(last,80,0,40,10);
        container.Size=[70,100,0];
        first.Size=second.Size=last.Size=[30,20,0];
        layout.ListWraps=true;
        layout.VerticalFlex="SpaceEvenly";
        view=Render();
        Check(first,0,20,35,20);
        Check(second,35,20,35,20);
        Check(last,0,60,70,20);
        var geometry=GuiRenderService.GetGuiLayoutGeometry(view,layout);
        if(Math.Abs(geometry[0]-70)>.01||Math.Abs(geometry[1]-60)>.01)throw new Exception("Flex content extent mismatch: "+string.Join(",",geometry));
        Console.WriteLine("LOCAL_LIST_FLEX_DISTRIBUTION_VISUAL_OK");
    }
}

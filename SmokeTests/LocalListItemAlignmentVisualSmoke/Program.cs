using BullerStudio.Models;
using BullerStudio.Services;
using System.Windows;

internal static class Program
{
    [STAThread]
    public static void Main()
    {
        var scene=new GameProject();
        var parent=new SceneNode {Type="Frame",Name="Container",Size=[130,100,0],BorderSizePixel=0};
        var layout=new SceneNode {Type="UIListLayout",Name="List",LayoutDirection="Horizontal",VerticalAlignment="Bottom",HorizontalAlignment="Left",ItemLineAlignment="Start"};
        var first=new SceneNode {Type="Frame",Name="First",Size=[30,20,0],LayoutOrder=1,BorderSizePixel=0};
        var tall=new SceneNode {Type="Frame",Name="Tall",Size=[30,40,0],LayoutOrder=2,BorderSizePixel=0};
        var small=new SceneNode {Type="Frame",Name="Small",Size=[30,10,0],LayoutOrder=3,BorderSizePixel=0};
        var item=new SceneNode {Type="UIFlexItem",ItemLineAlignment="End"};
        small.Children.Add(item);
        parent.Children.AddRange([layout,first,tall,small]);
        scene.Gui.Children[0].Children.Add(parent);
        System.Windows.Controls.Canvas Render()
        {
            var viewport=GuiRenderService.Render(scene,true,180,120);
            viewport.Measure(new Size(180,120));
            viewport.Arrange(new Rect(0,0,180,120));
            viewport.UpdateLayout();
            return viewport;
        }
        var view=Render();
        void Check(SceneNode node,double x,double y,double width,double height)
        {
            var actual=GuiRenderService.GetGuiAbsoluteGeometry(view,node);
            var expected=new[]{x,y,width,height};
            if(actual.Take(4).Zip(expected,(a,b)=>Math.Abs(a-b)).Any(delta=>delta>.01))throw new Exception(node.Name+" geometry "+string.Join(",",actual));
        }
        Check(first,0,60,30,20);
        Check(tall,30,60,30,40);
        Check(small,60,90,30,10);
        layout.ItemLineAlignment="Stretch";
        item.ItemLineAlignment="Center";
        view=Render();
        Check(first,0,60,30,40);
        Check(small,60,75,30,10);
        parent.Size=[70,100,0];
        layout.ListWraps=true;
        layout.ItemLineAlignment="Center";
        layout.VerticalAlignment="Top";
        item.ItemLineAlignment="Automatic";
        view=Render();
        Check(first,0,10,30,20);
        Check(tall,30,0,30,40);
        Check(small,0,40,30,10);
        Console.WriteLine("LOCAL_LIST_ITEM_ALIGNMENT_VISUAL_OK");
    }
}

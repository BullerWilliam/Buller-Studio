using BullerStudio.Models;
using BullerStudio.Services;
using System.Windows;

internal static class Program
{
    [STAThread]
    public static void Main()
    {
        var scene=new GameProject();
        var horizontal=new SceneNode {Type="Frame",Name="Horizontal",Size=[100,120,0],BorderSizePixel=0};
        var hLayout=new SceneNode {Type="UIListLayout",Name="HLayout",LayoutDirection="Horizontal",ListWraps=true,LayoutSpacing=10,HorizontalAlignment="Center",VerticalAlignment="Top"};
        horizontal.Children.Add(hLayout);
        var hItems=new[]{new SceneNode {Type="Frame",Name="A",Size=[40,20,0],LayoutOrder=1,BorderSizePixel=0},new SceneNode {Type="Frame",Name="B",Size=[40,30,0],LayoutOrder=2,BorderSizePixel=0},new SceneNode {Type="Frame",Name="C",Size=[40,20,0],LayoutOrder=3,BorderSizePixel=0}};
        horizontal.Children.AddRange(hItems);
        var vertical=new SceneNode {Type="Frame",Name="Vertical",Position=[130,0,0],Size=[110,100,0],BorderSizePixel=0};
        var vLayout=new SceneNode {Type="UIListLayout",Name="VLayout",LayoutDirection="Vertical",ListWraps=true,LayoutSpacing=10,HorizontalAlignment="Left",VerticalAlignment="Top"};
        vertical.Children.Add(vLayout);
        var vItems=new[]{new SceneNode {Type="Frame",Name="D",Size=[20,40,0],LayoutOrder=1,BorderSizePixel=0},new SceneNode {Type="Frame",Name="E",Size=[30,40,0],LayoutOrder=2,BorderSizePixel=0},new SceneNode {Type="Frame",Name="F",Size=[20,40,0],LayoutOrder=3,BorderSizePixel=0}};
        vertical.Children.AddRange(vItems);
        scene.Gui.Children[0].Children.AddRange([horizontal,vertical]);
        var viewport=GuiRenderService.Render(scene,true,280,150);
        viewport.Measure(new Size(280,150));
        viewport.Arrange(new Rect(0,0,280,150));
        viewport.UpdateLayout();
        void Position(SceneNode node,double x,double y)
        {
            var geometry=GuiRenderService.GetGuiAbsoluteGeometry(viewport,node);
            if(Math.Abs(geometry[0]-x)>.01||Math.Abs(geometry[1]-y)>.01)throw new Exception("Wrapped child location mismatch: "+node.Name+" "+string.Join(",",geometry));
        }
        void Extent(SceneNode layout,double width,double height)
        {
            var geometry=GuiRenderService.GetGuiLayoutGeometry(viewport,layout);
            if(Math.Abs(geometry[0]-width)>.01||Math.Abs(geometry[1]-height)>.01)throw new Exception("Wrapped content extent mismatch: "+layout.Name+" "+string.Join(",",geometry));
        }
        Position(hItems[0],5,0);
        Position(hItems[1],55,0);
        Position(hItems[2],30,40);
        Position(vItems[0],130,0);
        Position(vItems[1],130,50);
        Position(vItems[2],170,0);
        Extent(hLayout,90,60);
        Extent(vLayout,60,90);
        foreach(var item in hItems)item.Children.Add(new SceneNode {Type="UIFlexItem",FlexMode="Fill"});
        viewport=GuiRenderService.Render(scene,true,280,150);
        viewport.Measure(new Size(280,150));
        viewport.Arrange(new Rect(0,0,280,150));
        viewport.UpdateLayout();
        Position(hItems[0],0,0);
        Position(hItems[1],55,0);
        Position(hItems[2],0,40);
        var first=GuiRenderService.GetGuiAbsoluteGeometry(viewport,hItems[0]);
        var last=GuiRenderService.GetGuiAbsoluteGeometry(viewport,hItems[2]);
        if(Math.Abs(first[2]-45)>.01||Math.Abs(last[2]-100)>.01)throw new Exception("Flex expansion did not operate independently per wrapped row.");
        Extent(hLayout,100,60);
        Console.WriteLine("LOCAL_LIST_WRAP_VISUAL_OK");
    }
}

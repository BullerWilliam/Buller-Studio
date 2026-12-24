using BullerStudio.Models;
using BullerStudio.Services;
using System.Windows;

internal static class Program
{
    [STAThread]
    public static void Main()
    {
        var scene=new GameProject();var screen=scene.Gui.Children[0];
        var group=new SceneNode {Type="Frame",Name="Group",Size=[150,70,0],Position=[0,0,0],GuiSelectionGroup=true,BorderSizePixel=0};
        var a=new SceneNode {Type="TextButton",Name="A",Size=[20,20,0],Position=[10,10,0],BorderSizePixel=0};
        var b=new SceneNode {Type="TextButton",Name="B",Size=[20,20,0],Position=[100,10,0],BorderSizePixel=0};
        var c=new SceneNode {Type="TextButton",Name="C",Size=[20,20,0],Position=[45,10,0],BorderSizePixel=0};
        var d=new SceneNode {Type="TextButton",Name="D",Size=[20,20,0],Position=[170,10,0],BorderSizePixel=0};
        group.Children.AddRange([a,b]);screen.Children.AddRange([group,c,d]);
        var view=GuiRenderService.Render(scene,true,220,100);view.Measure(new Size(220,100));view.Arrange(new Rect(0,0,220,100));view.UpdateLayout();
        var candidates=GuiRenderService.ReadLocalGuiSelectionCandidates(view);
        var first=candidates.Single(item=>ReferenceEquals(item.Node,a));var second=candidates.Single(item=>ReferenceEquals(item.Node,b));
        SceneNode? Parent(SceneNode node)=>ReferenceEquals(node,a)||ReferenceEquals(node,b)?group:ReferenceEquals(node,c)||ReferenceEquals(node,d)||ReferenceEquals(node,group)?screen:null;
        if(!ReferenceEquals(LocalGuiSelectionCandidate.Directional(first,candidates,"Right")?.Node,c))throw new Exception("Nearest geometry fixture mismatch.");
        if(!ReferenceEquals(LocalGuiSelectionCandidate.DirectionalWithinGroups(first,candidates,"Right",Parent)?.Node,b))throw new Exception("Group did not prioritize actual rendered descendant.");
        LocalGuiSelectionCandidate.SetGroupBehavior(group,"SelectionBehaviorRight","Stop");
        if(LocalGuiSelectionCandidate.DirectionalWithinGroups(second,candidates,"Right",Parent) is not null)throw new Exception("Group Stop escaped.");
        LocalGuiSelectionCandidate.SetGroupBehavior(group,"SelectionBehaviorRight","Escape");
        if(!ReferenceEquals(LocalGuiSelectionCandidate.DirectionalWithinGroups(second,candidates,"Right",Parent)?.Node,d))throw new Exception("Group Escape did not reach actual external candidate.");
        Console.WriteLine("LOCAL_GUI_SELECTION_GROUP_VISUAL_OK");
    }
}

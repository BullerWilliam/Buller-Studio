using BullerStudio.Models;
using BullerStudio.Services;
using System.Windows;
using WattleScript.Interpreter;

internal static class Program
{
    [STAThread]
    public static void Main()
    {
        var scene=new GameProject();var player=new SceneNode {Type="Player",Name="LocalPlayer"};var pg=new SceneNode {Type="PlayerGui",Name="PlayerGui"};var screen=new SceneNode {Type="ScreenGui",Name="Screen"};var panel=new SceneNode {Type="Frame",Name="Panel",Size=[180,80,0],BorderSizePixel=0};
        var a=new SceneNode {Type="TextButton",Name="A",Size=[70,40,0],BorderSizePixel=0,LayoutOrder=1};var b=new SceneNode {Type="TextButton",Name="B",Size=[70,40,0],BorderSizePixel=0,LayoutOrder=2};
        var layout=new SceneNode {Type="UIPageLayout",Name="Layout",SortOrder="LayoutOrder",FillDirection="Horizontal",CurrentPageIndex=1,Circular=false};
        panel.Children.AddRange([a,b,layout]);screen.Children.Add(panel);pg.Children.Add(screen);player.Children.Add(pg);scene.Players.Children.Add(player);
        var script=new GameScript {Source="""
local g=game:GetService("GuiService");local p=game.Players.LocalPlayer.PlayerGui.Screen.Panel
g.SelectedObject=p.A;print("READY");task.wait(.1);assert(p.Layout.CurrentPage==p.B and g.SelectedObject==p.B)
print("LOCAL_PAGE_GAMEPAD_VISUAL_OK")
"""};scene.Scripts.Add(script);var logs=new List<string>();
        System.Windows.Controls.Canvas Render()
        {
            var canvas=GuiRenderService.Render(scene,true,220,100,screenGuiRoot:pg);canvas.Measure(new Size(220,100));canvas.Arrange(new Rect(0,0,220,100));canvas.UpdateLayout();return canvas;
        }
        var view=Render();
        var runtime=new LuaXRuntime(scene,propertyChanged:(node,property,_)=>{if(ReferenceEquals(node,layout)&&property=="CurrentPageIndex")view=Render();},output:logs.Add);
        runtime.SetLocalGuiSelectionHost(()=>GuiRenderService.ReadLocalGuiSelectionCandidates(view));
        runtime.Run(script.Id);
        void Until(string mark){for(int i=0;i<30&&!logs.Contains(mark);i++)runtime.Update(.025f);if(!logs.Contains(mark))throw new Exception(string.Join(Environment.NewLine,logs));}
        Until("READY");
        if(GuiRenderService.ReadLocalGuiSelectionCandidates(view).Any(item=>ReferenceEquals(item.Node,b)))throw new Exception("Inactive page rendered.");
        if(!runtime.HandleLocalGuiNavigation("DPadRight"))throw new Exception("Rendered page navigation not handled.");
        Until("LOCAL_PAGE_GAMEPAD_VISUAL_OK");
        var selected=runtime.GetLocalSelectedGuiCandidate();if(!ReferenceEquals(selected?.Node,b)||GuiRenderService.ReadLocalGuiSelectionCandidates(view).Any(item=>ReferenceEquals(item.Node,a)))throw new Exception("Rendered page selection did not update.");
        GuiRenderService.UpdateLocalGuiSelectionAdorner(view,selected);
        Console.WriteLine("LOCAL_PAGE_GAMEPAD_VISUAL_OK");
    }
}

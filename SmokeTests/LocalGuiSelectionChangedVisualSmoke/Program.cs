using BullerStudio.Models;
using BullerStudio.Services;
using System.Windows;

internal static class Program
{
    [STAThread]
    public static void Main()
    {
        var scene=new GameProject();var player=new SceneNode {Type="Player",Name="LocalPlayer"};var pg=new SceneNode {Type="PlayerGui",Name="PlayerGui"};var screen=new SceneNode {Type="ScreenGui",Name="Screen"};var panel=new SceneNode {Type="Frame",Name="Panel",Size=[180,80,0],BorderSizePixel=0};
        var a=new SceneNode {Type="TextButton",Name="A",Size=[30,20,0],Position=[10,10,0],BorderSizePixel=0};var b=new SceneNode {Type="TextButton",Name="B",Size=[30,20,0],Position=[90,10,0],BorderSizePixel=0};
        panel.Children.AddRange([a,b]);screen.Children.Add(panel);pg.Children.Add(screen);player.Children.Add(pg);scene.Players.Children.Add(player);
        var script=new GameScript {Source="""
local g=game:GetService("GuiService");local s=game.Players.LocalPlayer.PlayerGui.Screen;local p=s.Panel
local a,b=p.A,p.B;local n=0
s.SelectionChanged:Connect(function(own,old,new,...) assert(own==false and select("#",...)==0);if n==0 then assert(old==nil and new==a) else assert(old==a and new==b) end;n=n+1 end)
g.SelectedObject=a;print("READY");task.wait(.1);assert(g.SelectedObject==b and n==2)
print("LOCAL_GUI_SELECTION_CHANGED_VISUAL_OK")
"""};scene.Scripts.Add(script);var logs=new List<string>();var runtime=new LuaXRuntime(scene,output:logs.Add);
        var view=GuiRenderService.Render(scene,true,220,100,screenGuiRoot:pg);view.Measure(new Size(220,100));view.Arrange(new Rect(0,0,220,100));view.UpdateLayout();
        runtime.SetLocalGuiSelectionHost(()=>GuiRenderService.ReadLocalGuiSelectionCandidates(view));
        runtime.Run(script.Id);
        void Until(string mark){for(int i=0;i<30&&!logs.Contains(mark);i++)runtime.Update(.025f);if(!logs.Contains(mark))throw new Exception(string.Join(Environment.NewLine,logs));}
        Until("READY");if(!runtime.HandleLocalGuiNavigation("DPadRight"))throw new Exception("Rendered navigation not handled.");
        Until("LOCAL_GUI_SELECTION_CHANGED_VISUAL_OK");
        GuiRenderService.UpdateLocalGuiSelectionAdorner(view,runtime.GetLocalSelectedGuiCandidate());
        Console.WriteLine("LOCAL_GUI_SELECTION_CHANGED_VISUAL_OK");
    }
}

using BullerStudio.Models;
using BullerStudio.Services;
using System.Windows;

internal static class Program
{
    [STAThread]
    public static void Main()
    {
        var scene=new GameProject();var player=new SceneNode {Type="Player",Name="LocalPlayer"};var pg=new SceneNode {Type="PlayerGui",Name="PlayerGui"};var screen=new SceneNode {Type="ScreenGui",Name="Screen"};var panel=new SceneNode {Type="Frame",Name="Panel",Size=[140,80,0],BorderSizePixel=0,ClipsDescendants=true};
        var a=new SceneNode {Type="TextButton",Name="A",Size=[45,35,0],Position=[5,5,0],BorderSizePixel=0};var b=new SceneNode {Type="ImageButton",Name="B",Size=[45,35,0],Position=[70,5,0],BorderSizePixel=0};
        panel.Children.AddRange([a,b]);screen.Children.Add(panel);pg.Children.Add(screen);player.Children.Add(pg);scene.Players.Children.Add(player);
        var script=new GameScript {Source="""
local p=game.Players.LocalPlayer.PlayerGui.Screen.Panel
p.A.Activated:Connect(function(input,count) print("A:"..input.KeyCode..":"..count) end)
p.B.Activated:Connect(function(input,count) print("B:"..input.KeyCode..":"..count) end)
game.GuiService.SelectedObject=p.A
"""};scene.Scripts.Add(script);
        var view=GuiRenderService.Render(scene,true,180,120,screenGuiRoot:pg);view.Measure(new Size(180,120));view.Arrange(new Rect(0,0,180,120));view.UpdateLayout();
        var logs=new List<string>();var runtime=new LuaXRuntime(scene,output:logs.Add);runtime.SetWindowFocused(true);runtime.SetLocalGuiSelectionHost(()=>GuiRenderService.ReadLocalGuiSelectionCandidates(view));runtime.Run(script.Id);
        void Input(bool down,double time)=>runtime.HandleLocalSelectedActivation("ButtonA","Gamepad1",down,false,false,false,time);
        Input(true,1);Input(false,1.1);
        if(!runtime.HandleLocalGuiNavigation("DPadRight"))throw new Exception("Native rendered candidate navigation unavailable.");
        var selected=runtime.GetLocalSelectedGuiCandidate();if(selected?.Node!=b)throw new Exception("Wrong rendered selected target.");
        Input(true,2);Input(false,2.1);
        b.Visible=false;runtime.GetLocalSelectedGuiCandidate();Input(true,3);Input(false,3.1);
        if(!logs.Where(x=>x.StartsWith("A:")||x.StartsWith("B:")).SequenceEqual(new[]{"A:ButtonA:0","B:ButtonA:0"}))throw new Exception("Rendered selection activation mismatch.");
        Console.WriteLine("LOCAL_SELECTED_GUI_ACTIVATION_VISUAL_OK");
    }
}

using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();var player=new SceneNode {Type="Player",Name="LocalPlayer"};var pg=new SceneNode {Type="PlayerGui",Name="PlayerGui"};var screen=new SceneNode {Type="ScreenGui",Name="Screen"};var panel=new SceneNode {Type="Frame",Name="Panel"};
var a=new SceneNode {Type="TextButton",Name="A"};var b=new SceneNode {Type="ImageButton",Name="B"};var c=new SceneNode {Type="TextBox",Name="C"};panel.Children.AddRange([a,b,c]);screen.Children.Add(panel);pg.Children.Add(screen);player.Children.Add(pg);scene.Players.Children.Add(player);
var script=new GameScript {Source="""
local g=game:GetService("GuiService");local p=game.Players.LocalPlayer.PlayerGui.Screen.Panel
for _,button in ipairs({p.A,p.B}) do
 button.Activated:Connect(function(input,count,...) assert(select("#",...)==0 and typeof(input)=="InputObject" and input.UserInputState==Enum.UserInputState.End);print("ACT:"..button.Name..":"..input.UserInputType..":"..input.KeyCode..":"..count) end)
 button.SecondaryActivated:Connect(function(input,...) assert(select("#",...)==0 and typeof(input)=="InputObject");print("SECOND:"..button.Name..":"..input.UserInputType..":"..input.KeyCode) end)
 button.MouseButton1Click:Connect(function() error("nonmouse activation must not fire MouseButton1Click") end)
 button.MouseButton2Click:Connect(function() error("nonmouse secondary must not fire MouseButton2Click") end)
end
g.SelectedObject=p.A;print("READY")
"""};var chooseB=new GameScript {Source="game.GuiService.SelectedObject=game.Players.LocalPlayer.PlayerGui.Screen.Panel.B"};var chooseA=new GameScript {Source="game.GuiService.SelectedObject=game.Players.LocalPlayer.PlayerGui.Screen.Panel.A"};var chooseC=new GameScript {Source="game.GuiService.SelectedObject=game.Players.LocalPlayer.PlayerGui.Screen.Panel.C"};
var disable=new GameScript {Source="local b=game.Players.LocalPlayer.PlayerGui.Screen.Panel.B;b.Interactable=false;b.Interactable=true"};var disableActive=new GameScript {Source="game.Players.LocalPlayer.PlayerGui.Screen.Panel.B.Active=false"};var enableActive=new GameScript {Source="game.Players.LocalPlayer.PlayerGui.Screen.Panel.B.Active=true"};scene.Scripts.AddRange([script,chooseB,chooseA,chooseC,disable,disableActive,enableActive]);var logs=new List<string>();var focuses=new List<string>();var runtime=new LuaXRuntime(scene,output:logs.Add,focusTextBox:(id,focus)=>{if(focus)focuses.Add(id);});
runtime.SetLocalGuiSelectionHost(()=>[new(a,10,10,20,20),new(b,50,10,20,20),new(c,10,50,20,20)]);runtime.SetWindowFocused(true);runtime.Run(script.Id);if(!logs.Contains("READY"))throw new Exception(string.Join(Environment.NewLine,logs));
runtime.SetGamepadAvailable(true);
var method=typeof(LuaXRuntime).GetMethod("HandleLocalSelectedActivation")??throw new Exception("Missing selected GUI activation handler.");
bool Input(string key,string device,bool down,double time,bool repeat=false,bool alt=false,bool canceled=false)=>method.Invoke(runtime,[key,device,down,repeat,alt,canceled,time]) is true;
void Press(string key,string device,double time,bool alt=false){if(!Input(key,device,true,time,alt:alt)||!Input(key,device,false,time+.05,alt:alt))throw new Exception("Selected control did not consume matched input.");}
Press("ButtonA","Gamepad1",1);Press("ButtonA","Gamepad1",1.2);
Input("ButtonA","Gamepad1",true,1.4);runtime.Run(chooseB.Id);Input("ButtonA","Gamepad1",false,1.5);runtime.Run(disableActive.Id);
if(Input("ButtonA","Gamepad1",true,1.6)||Input("ButtonA","Gamepad1",false,1.65))throw new Exception("Inactive selected button consumed activation.");
runtime.Run(enableActive.Id);
Press("ButtonA","Gamepad1",2);Press("ButtonR3","Gamepad1",2.2);if(!Input("Return","Keyboard",true,3,alt:true)||!Input("Return","Keyboard",false,3.05))throw new Exception("Alt+Return release lost modifier intent.");
Input("Return","Keyboard",true,4);Input("Return","Keyboard",true,4.1,repeat:true);Input("Return","Keyboard",false,4.2);
Input("ButtonA","Gamepad1",true,5);runtime.SetWindowFocused(false);Input("ButtonA","Gamepad1",false,5.1);if(Input("ButtonA","Gamepad1",true,5.2))throw new Exception("Unfocused press accepted.");runtime.SetWindowFocused(true);
Input("ButtonA","Gamepad1",true,6);Input("ButtonA","Gamepad1",false,6.1,canceled:true);
Input("ButtonA","Gamepad1",true,7);runtime.SetSimulationPaused(true);Input("ButtonA","Gamepad1",false,7.1);runtime.SetSimulationPaused(false);
Input("ButtonA","Gamepad1",true,7.3);runtime.Run(disable.Id);Input("ButtonA","Gamepad1",false,7.4);
runtime.Run(chooseC.Id);if(Input("ButtonR3","Gamepad1",true,7.8))throw new Exception("TextBox secondary accepted.");Press("ButtonA","Gamepad1",8);
var expected=new[]{"ACT:A:Gamepad1:ButtonA:0","ACT:A:Gamepad1:ButtonA:1","ACT:B:Gamepad1:ButtonA:0","SECOND:B:Gamepad1:ButtonR3","SECOND:B:Keyboard:Return","ACT:B:Keyboard:Return:0"};
if(!logs.Where(x=>x.StartsWith("ACT:")||x.StartsWith("SECOND:")).SequenceEqual(expected)||!focuses.SequenceEqual([c.Id])||logs.Any(x=>x.Contains("nonmouse activation")||x.Contains("nonmouse secondary")))throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LOCAL_SELECTED_GUI_ACTIVATION_OK");

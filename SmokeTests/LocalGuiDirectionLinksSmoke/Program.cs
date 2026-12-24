using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();var player=new SceneNode {Type="Player",Name="LocalPlayer"};var pg=new SceneNode {Type="PlayerGui",Name="PlayerGui"};var screen=new SceneNode {Type="ScreenGui",Name="Screen"};var panel=new SceneNode {Type="Frame",Name="Panel"};
var a=new SceneNode {Type="TextButton",Name="A"};var b=new SceneNode {Type="ImageButton",Name="B"};var c=new SceneNode {Type="TextBox",Name="C"};
a.Children.Add(new SceneNode {Type="Folder",Name="NextSelectionRight"});panel.Children.AddRange([a,b,c]);screen.Children.Add(panel);pg.Children.Add(screen);player.Children.Add(pg);scene.Players.Children.Add(player);
var script=new GameScript {Source="""
local g=game:GetService("GuiService");local p=game.Players.LocalPlayer.PlayerGui.Screen.Panel
assert(p.A.NextSelectionRight==nil,"direction property not reserved")
assert(p.A:FindFirstChild("NextSelectionRight")~=nil)
assert(not pcall(function() p.A.NextSelectionRight=p.A:FindFirstChild("NextSelectionRight") end))
local changes=0
p.A:GetPropertyChangedSignal("NextSelectionRight"):Connect(function(...) assert(select("#",...)==0); changes=changes+1 end)
p.A.NextSelectionRight=p.C;p.A.NextSelectionRight=p.C
p.C.NextSelectionLeft=p.A
p.A.NextSelectionUp=p.B;p.A.NextSelectionDown=p.A
assert(p.A.NextSelectionRight==p.C and p.A.NextSelectionUp==p.B and p.A.NextSelectionDown==p.A)
local copy=p:Clone()
assert(copy.A.NextSelectionRight==copy.C and copy.C.NextSelectionLeft==copy.A and copy.A.NextSelectionDown==copy.A)
copy:Destroy()
g.SelectedObject=p.A;print("RIGHT");task.wait(.1);assert(g.SelectedObject==p.C,"explicit link did not override nearest")
print("LEFT");task.wait(.1);assert(g.SelectedObject==p.A)
p.C.Selectable=false;print("BLOCK");task.wait(.1);assert(g.SelectedObject==p.A)
p.C.Selectable=true;p.C.Visible=false;print("HIDDEN");task.wait(.1);assert(g.SelectedObject==p.A)
p.C.Visible=true;p.A.NextSelectionRight=nil;assert(p.A.NextSelectionRight==nil)
print("CLEAR");task.wait(.1);assert(g.SelectedObject==p.A and changes==2)
print("UP");task.wait(.1);assert(g.SelectedObject==p.B)
g.SelectedObject=p.A;p.A.NextSelectionRight=p.C;p.C:Destroy()
assert(p.A.NextSelectionRight==nil)
print("DESTROYED");task.wait(.1);assert(g.SelectedObject==p.A)
print("LOCAL_GUI_DIRECTION_LINKS_OK")
"""};scene.Scripts.Add(script);var logs=new List<string>();var runtime=new LuaXRuntime(scene,output:logs.Add);
runtime.SetLocalGuiSelectionHost(()=>[new(a,10,10,20,20),new(b,60,10,20,20),new(c,60,60,20,20)]);
runtime.Run(script.Id);
void Until(string ready){for(int i=0;i<30&&!logs.Contains(ready);i++)runtime.Update(.025f);if(!logs.Contains(ready))throw new Exception(string.Join(Environment.NewLine,logs));}
foreach(var step in new[]{("RIGHT","DPadRight"),("LEFT","DPadLeft"),("BLOCK","Right"),("HIDDEN","Right"),("CLEAR","Right"),("UP","DPadUp"),("DESTROYED","Right")})
{Until(step.Item1);if(!runtime.HandleLocalGuiNavigation(step.Item2))throw new Exception("Navigation not handled.");}
Until("LOCAL_GUI_DIRECTION_LINKS_OK");
Console.WriteLine("LOCAL_GUI_DIRECTION_LINKS_OK");

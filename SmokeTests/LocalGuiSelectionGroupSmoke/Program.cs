using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();var player=new SceneNode {Type="Player",Name="LocalPlayer"};var pg=new SceneNode {Type="PlayerGui",Name="PlayerGui"};var screen=new SceneNode {Type="ScreenGui",Name="Screen"};var group=new SceneNode {Type="Frame",Name="Group"};var nested=new SceneNode {Type="Frame",Name="Nested"};
var a=new SceneNode {Type="TextButton",Name="A"};var b=new SceneNode {Type="TextButton",Name="B"};var c=new SceneNode {Type="TextButton",Name="C"};var d=new SceneNode {Type="TextButton",Name="D"};
nested.Children.Add(a);group.Children.AddRange([nested,b]);screen.Children.AddRange([group,c,d]);pg.Children.Add(screen);player.Children.Add(pg);scene.Players.Children.Add(player);
var script=new GameScript {Source="""
local g=game:GetService("GuiService");local s=game.Players.LocalPlayer.PlayerGui.Screen;local p=s.Group;local a=p.Nested.A
assert(p.SelectionGroup==false and s.SelectionGroup==false and p.SelectionBehaviorRight==Enum.SelectionBehavior.Escape,"missing selection group defaults")
assert(not pcall(function() p.SelectionGroup=1 end) and not pcall(function() p.SelectionBehaviorRight="Bad" end))
local changes=0
p:GetPropertyChangedSignal("SelectionGroup"):Connect(function(...) assert(select("#",...)==0); changes=changes+1 end)
p.SelectionGroup=true;p.SelectionGroup=true
p.SelectionBehaviorLeft=Enum.SelectionBehavior.Stop;p.SelectionBehaviorUp=Enum.SelectionBehavior.Stop;p.SelectionBehaviorDown=Enum.SelectionBehavior.Stop
assert(p.SelectionBehaviorLeft==Enum.SelectionBehavior.Stop and p.SelectionBehaviorUp==Enum.SelectionBehavior.Stop and p.SelectionBehaviorDown==Enum.SelectionBehavior.Stop)
g.SelectedObject=a;print("PREFER");task.wait(.1);assert(g.SelectedObject==p.B,"group did not prefer inside")
p.SelectionBehaviorRight=Enum.SelectionBehavior.Stop
print("STOP");task.wait(.1);assert(g.SelectedObject==p.B,"group escaped Stop")
p.SelectionBehaviorRight=Enum.SelectionBehavior.Escape
print("ESCAPE");task.wait(.1);assert(g.SelectedObject==s.D,"group did not escape")
g.SelectedObject=a;p.Nested.SelectionGroup=true;p.Nested.SelectionBehaviorRight=Enum.SelectionBehavior.Stop
print("NESTED");task.wait(.1);assert(g.SelectedObject==a)
p.Nested.SelectionBehaviorRight=Enum.SelectionBehavior.Escape
print("OUTER");task.wait(.1);assert(g.SelectedObject==p.B)
g.SelectedObject=a;a.NextSelectionRight=s.C;p.SelectionBehaviorRight=Enum.SelectionBehavior.Stop
print("LINK_STOP");task.wait(.1);assert(g.SelectedObject==a)
p.SelectionBehaviorRight=Enum.SelectionBehavior.Escape
print("LINK_ESCAPE");task.wait(.1);assert(g.SelectedObject==s.C)
p.SelectionGroup=false;g.SelectedObject=p.B;p.SelectionBehaviorRight=Enum.SelectionBehavior.Stop
print("DISABLED");task.wait(.1);assert(g.SelectedObject==s.D and changes==2)
local clone=p:Clone();assert(clone.SelectionGroup==false and clone.SelectionBehaviorRight==Enum.SelectionBehavior.Stop);clone:Destroy()
print("LOCAL_GUI_SELECTION_GROUP_OK")
"""};scene.Scripts.Add(script);var logs=new List<string>();var runtime=new LuaXRuntime(scene,output:logs.Add);
runtime.SetLocalGuiSelectionHost(()=>[new(a,10,10,20,20),new(b,100,10,20,20),new(c,45,10,20,20),new(d,160,10,20,20)]);
runtime.Run(script.Id);
void Until(string ready){for(int i=0;i<30&&!logs.Contains(ready);i++)runtime.Update(.025f);if(!logs.Contains(ready))throw new Exception(string.Join(Environment.NewLine,logs));}
foreach(var mark in new[]{"PREFER","STOP","ESCAPE","NESTED","OUTER","LINK_STOP","LINK_ESCAPE","DISABLED"})
{Until(mark);if(!runtime.HandleLocalGuiNavigation("DPadRight"))throw new Exception("Navigation not handled.");}
Until("LOCAL_GUI_SELECTION_GROUP_OK");
Console.WriteLine("LOCAL_GUI_SELECTION_GROUP_OK");

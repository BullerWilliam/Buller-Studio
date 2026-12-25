using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();var player=new SceneNode {Type="Player",Name="LocalPlayer"};var pg=new SceneNode {Type="PlayerGui",Name="PlayerGui"};var screen=new SceneNode {Type="ScreenGui",Name="Screen"};var panel=new SceneNode {Type="Frame",Name="Panel"};
var page1=new SceneNode {Type="Frame",Name="Page1",LayoutOrder=1};var page2=new SceneNode {Type="Frame",Name="Page2",LayoutOrder=2};var page3=new SceneNode {Type="Frame",Name="Page3",LayoutOrder=3};
var layout=new SceneNode {Type="UIPageLayout",Name="Layout",Circular=false,SortOrder="LayoutOrder",FillDirection="Horizontal",CurrentPageIndex=1};
var a=new SceneNode {Type="TextButton",Name="A"};var b=new SceneNode {Type="TextButton",Name="B",GuiSelectionOrder=2};var bFirst=new SceneNode {Type="TextButton",Name="First",GuiSelectionOrder=-2};var c=new SceneNode {Type="TextButton",Name="C"};var outside=new SceneNode {Type="TextButton",Name="Outside"};
page1.Children.Add(a);page2.Children.AddRange([b,bFirst]);page3.Children.Add(c);panel.Children.AddRange([page1,page2,page3,layout]);screen.Children.AddRange([panel,outside]);pg.Children.Add(screen);player.Children.Add(pg);scene.Players.Children.Add(player);
var script=new GameScript {Source="""
local g=game:GetService("GuiService");local s=game.Players.LocalPlayer.PlayerGui.Screen;local p=s.Panel;local l=p.Layout
local a,b,c=p.Page1.A,p.Page2.First,p.Page3.C
assert(l.GamepadInputEnabled==true,"missing GamepadInputEnabled default")
assert(not pcall(function() l.GamepadInputEnabled=1 end))
local changes=0
l:GetPropertyChangedSignal("GamepadInputEnabled"):Connect(function(...) assert(select("#",...)==0);changes=changes+1 end)
a.NextSelectionRight=s.Outside
g.SelectedObject=a;print("RIGHT");task.wait(.1);assert(l.CurrentPage==p.Page2 and g.SelectedObject==b,"DPad did not override explicit link or select new page")
print("BUMPER");task.wait(.1);assert(l.CurrentPage==p.Page3 and g.SelectedObject==c)
print("EDGE");task.wait(.1);assert(l.CurrentPage==p.Page3 and g.SelectedObject==c)
l.Circular=true;print("WRAP");task.wait(.1);assert(l.CurrentPage==p.Page1 and g.SelectedObject==a)
l.FillDirection="Vertical";print("CROSS");task.wait(.1);assert(l.CurrentPage==p.Page1 and g.SelectedObject==s.Outside)
g.SelectedObject=a;print("DOWN");task.wait(.1);assert(l.CurrentPage==p.Page2 and g.SelectedObject==b)
print("PREVIOUS");task.wait(.1);assert(l.CurrentPage==p.Page1 and g.SelectedObject==a)
l.GamepadInputEnabled=false;l.GamepadInputEnabled=false;a.NextSelectionDown=s.Outside
print("DISABLED_BUMPER");task.wait(.1);assert(l.CurrentPage==p.Page1 and g.SelectedObject==a)
print("DISABLED_DIRECTION");task.wait(.1);assert(l.CurrentPage==p.Page1 and g.SelectedObject==s.Outside)
l.GamepadInputEnabled=true
task.wait(.1);assert(changes==2)
print("OUTSIDE");task.wait(.1);assert(l.CurrentPage==p.Page1)
print("LOCAL_PAGE_GAMEPAD_OK")
"""};scene.Scripts.Add(script);var logs=new List<string>();var runtime=new LuaXRuntime(scene,output:logs.Add);runtime.SetGamepadAvailable(true);
runtime.SetLocalGuiSelectionHost(()=>layout.CurrentPageIndex switch {1=>[new(a,10,10,20,20),new(outside,160,10,20,20)],2=>[new(b,10,10,20,20),new(bFirst,55,10,20,20),new(outside,160,10,20,20)],_=>[new(c,10,10,20,20),new(outside,160,10,20,20)]});
runtime.Run(script.Id);
void Until(string ready){for(int i=0;i<60&&!logs.Contains(ready);i++)runtime.Update(.025f);if(!logs.Contains(ready))throw new Exception(string.Join(Environment.NewLine,logs));}
foreach(var step in new[]{("RIGHT","DPadRight",true),("BUMPER","ButtonR1",true),("EDGE","DPadRight",true),("WRAP","ButtonR1",true),("CROSS","DPadRight",true),("DOWN","DPadDown",true),("PREVIOUS","ButtonL1",true),("DISABLED_BUMPER","ButtonR1",false),("DISABLED_DIRECTION","DPadDown",true),("OUTSIDE","ButtonR1",false)})
{Until(step.Item1);if(runtime.HandleLocalGuiNavigation(step.Item2)!=step.Item3)throw new Exception("Navigation handling mismatch: "+step.Item1);}
Until("LOCAL_PAGE_GAMEPAD_OK");
Console.WriteLine("LOCAL_PAGE_GAMEPAD_OK");

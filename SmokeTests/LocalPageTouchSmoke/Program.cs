using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();var parent=new SceneNode {Type="Frame",Name="Container"};
var layout=new SceneNode {Type="UIPageLayout",Name="Pages",CurrentPageIndex=1};
layout.Children.Add(new SceneNode {Type="Folder",Name="TouchInputEnabled"});
layout.Children.Add(new SceneNode {Type="Folder",Name="FillDirection"});
var first=new SceneNode {Type="Frame",Name="First",LayoutOrder=1};var second=new SceneNode {Type="Frame",Name="Second",LayoutOrder=2};
parent.Children.AddRange([layout,first,second]);scene.Gui.Children[0].Children.Add(parent);
var script=new GameScript {Source="""
local p=game.StarterGui.ScreenGui.Container
local l=p.Pages
assert(l.TouchInputEnabled==true,"missing TouchInputEnabled")
assert(l.FillDirection==Enum.FillDirection.Horizontal)
assert(l:FindFirstChild("TouchInputEnabled")~=nil and l:FindFirstChild("FillDirection")~=nil)
local t,d,changes=0,0,0
l:GetPropertyChangedSignal("TouchInputEnabled"):Connect(function(...) assert(select("#",...)==0); t=t+1 end)
l:GetPropertyChangedSignal("FillDirection"):Connect(function(...) assert(select("#",...)==0); d=d+1 end)
l:GetPropertyChangedSignal("CurrentPage"):Connect(function(...) assert(select("#",...)==0); changes=changes+1 end)
l.TouchInputEnabled=false
l.TouchInputEnabled=false
assert(not pcall(function() l.TouchInputEnabled=1 end))
assert(not pcall(function() l.FillDirection="bad" end))
local clone=l:Clone();assert(clone.TouchInputEnabled==false and clone.FillDirection==Enum.FillDirection.Horizontal)
task.wait(.1)
assert(l.CurrentPage==p.First)
l:SetProperty("TouchInputEnabled",true)
task.wait(.2)
assert(l.CurrentPage==p.Second and changes==1)
l:SetProperty("FillDirection",Enum.FillDirection.Vertical)
l.FillDirection=Enum.FillDirection.Vertical
task.wait(.2)
assert(l.CurrentPage==p.First and changes==2 and t==2 and d==1)
print("LOCAL_PAGE_TOUCH_OK")
"""};scene.Scripts.Add(script);
var logs=new List<string>();var runtime=new LuaXRuntime(scene,output:logs.Add);runtime.Run(script.Id);runtime.Update(.025f);
var navigate=typeof(LuaXRuntime).GetMethod("TryNavigateLocalPageTouch");
bool Swipe(string p,string page,double dx,double dy)=>navigate?.Invoke(runtime,[layout.Id,p,page,dx,dy]) is true;
if(navigate is not null&&Swipe(parent.Id,first.Id,-40,0))throw new Exception("Disabled touch navigated.");
for(int i=0;i<5;i++)runtime.Update(.025f);
if(navigate is not null)
{
    if(Swipe("wrong",first.Id,-50,0)||Swipe(parent.Id,second.Id,-50,0)||Swipe(parent.Id,first.Id,10,0)||Swipe(parent.Id,first.Id,-20,-50)||Swipe(parent.Id,first.Id,double.NaN,0))throw new Exception("Invalid swipe consumed.");
    if(!Swipe(parent.Id,first.Id,-50,0)||Swipe(parent.Id,first.Id,50,0))throw new Exception("Horizontal or stale swipe mismatch.");
}
for(int i=0;i<9;i++)runtime.Update(.025f);
if(navigate is not null)
{
    if(Swipe(parent.Id,second.Id,50,0)||!Swipe(parent.Id,second.Id,0,50))throw new Exception("Vertical swipe mismatch.");
}
for(int i=0;i<15;i++)runtime.Update(.025f);
if(!logs.Contains("LOCAL_PAGE_TOUCH_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LOCAL_PAGE_TOUCH_OK");

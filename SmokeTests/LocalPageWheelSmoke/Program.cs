using BullerStudio.Models;
using BullerStudio.Services;

var project=new GameProject();
var parent=new SceneNode {Type="Frame",Name="Container"};
var layout=new SceneNode {Type="UIPageLayout",Name="Pages",CurrentPageIndex=1};
layout.Children.Add(new SceneNode {Type="Folder",Name="ScrollWheelInputEnabled"});
var a=new SceneNode {Type="Frame",Name="Alpha",LayoutOrder=1};
var b=new SceneNode {Type="Frame",Name="Beta",LayoutOrder=2};
var c=new SceneNode {Type="Frame",Name="Charlie",LayoutOrder=3,Visible=false};
parent.Children.AddRange([layout,a,b,c]);
project.Gui.Children[0].Children.Add(parent);
var script=new GameScript {Source="""
local p=game.StarterGui.ScreenGui.Container
local l=p.Pages
assert(l.ScrollWheelInputEnabled==true,"missing ScrollWheelInputEnabled")
assert(l:FindFirstChild("ScrollWheelInputEnabled")~=nil)
local settings=0
local pages=0
l:GetPropertyChangedSignal("ScrollWheelInputEnabled"):Connect(function(...) assert(select("#",...)==0); settings=settings+1 end)
l:GetPropertyChangedSignal("CurrentPage"):Connect(function(...) assert(select("#",...)==0); pages=pages+1 end)
l.ScrollWheelInputEnabled=false
l.ScrollWheelInputEnabled=false
assert(not pcall(function() l.ScrollWheelInputEnabled=1 end))
local clone=l:Clone()
assert(clone.ScrollWheelInputEnabled==false)
assert(l:GetProperty("ScrollWheelInputEnabled")==false)
task.wait(.1)
assert(l.CurrentPage==p.Alpha)
l:SetProperty("ScrollWheelInputEnabled",true)
task.wait(.2)
assert(l.CurrentPage==p.Alpha and pages==2 and settings==2)
l.Circular=true
task.wait(.2)
assert(l.CurrentPage==p.Beta and pages==3)
print("LOCAL_PAGE_WHEEL_OK")
"""};
project.Scripts.Add(script);
var logs=new List<string>();
var runtime=new LuaXRuntime(project,output:logs.Add);
runtime.Run(script.Id);
runtime.Update(.025f);
var navigate=typeof(LuaXRuntime).GetMethod("TryNavigateLocalPageWheel");
bool Wheel(string parentId,int delta)=>navigate?.Invoke(runtime,[layout.Id,parentId,delta]) is true;
if(navigate is not null && Wheel(parent.Id,-120))throw new Exception("Disabled page wheel consumed input.");
for(int i=0;i<5;i++)runtime.Update(.025f);
if(navigate is not null)
{
    if(Wheel("wrong",120)||Wheel(parent.Id,0))throw new Exception("Invalid page target consumed input.");
    if(!Wheel(parent.Id,120)||!Wheel(parent.Id,-120)||!Wheel(parent.Id,-120)||!Wheel(parent.Id,120))
        throw new Exception("Enabled wheel did not navigate.");
}
for(int i=0;i<9;i++)runtime.Update(.025f);
if(navigate is not null && !Wheel(parent.Id,120))throw new Exception("Circular wheel failed.");
for(int i=0;i<15;i++)runtime.Update(.025f);
if(!logs.Contains("LOCAL_PAGE_WHEEL_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LOCAL_PAGE_WHEEL_OK");

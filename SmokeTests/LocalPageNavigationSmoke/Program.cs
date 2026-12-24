using BullerStudio.Models;
using BullerStudio.Services;

var project=new GameProject();
var parent=new SceneNode {Type="Frame",Name="Container"};
var layout=new SceneNode {Type="UIPageLayout",Name="Pages",SortOrder="Name",Circular=false,CurrentPageIndex=2};
var a=new SceneNode {Type="Frame",Name="Alpha"};
var b=new SceneNode {Type="Frame",Name="Beta"};
var c=new SceneNode {Type="Frame",Name="Charlie"};
var hidden=new SceneNode {Type="Frame",Name="AHidden",Visible=false};
var folder=new SceneNode {Type="Folder",Name="Folder"};
folder.Children.Add(new SceneNode {Type="Frame",Name="AChild"});
parent.Children.AddRange([layout,b,hidden,c,folder,a]);
project.Gui.Children[0].Children.Add(parent);
var script=new GameScript {Source="""
local p=game.StarterGui.ScreenGui.Container
local l=p.Pages
assert(l.CurrentPage==p.Beta,"page list must skip hidden pages")
assert(not pcall(function() l.CurrentPage=p.Alpha end))
assert(not pcall(function() l:SetProperty("CurrentPage",p.Alpha) end))
local changes=0
l:GetPropertyChangedSignal("CurrentPage"):Connect(function(...) assert(select("#",...)==0); changes=changes+1 end)
l:JumpToIndex(0)
assert(l.CurrentPage==p.Alpha and l.CurrentPageIndex==1)
l:Previous()
assert(l.CurrentPage==p.Alpha)
l:JumpToIndex(-1)
assert(l.CurrentPage==p.Charlie and l.CurrentPageIndex==3)
l:Next()
assert(l.CurrentPage==p.Charlie)
l:JumpToIndex(4)
assert(l.CurrentPage==p.Beta)
l:JumpTo(p.Alpha)
assert(l.CurrentPage==p.Alpha)
assert(not pcall(function() l:JumpTo(p.Folder.AChild) end))
assert(not pcall(function() l:JumpTo(p.AHidden) end))
assert(not pcall(function() l:JumpTo(nil) end))
assert(not pcall(function() l:JumpTo({Id=p.Alpha.Id}) end))
assert(not pcall(function() l:JumpToIndex(1.5) end))
l:JumpToIndex(0)
task.wait(.05)
assert(changes==4)
p.Alpha.Visible=false
l:JumpToIndex(0)
assert(l.CurrentPage==p.Beta)
print("LOCAL_PAGE_NAVIGATION_OK")
"""};
project.Scripts.Add(script);
var logs=new List<string>();
var runtime=new LuaXRuntime(project,output:logs.Add);
runtime.Run(script.Id);
for(int i=0;i<15;i++)runtime.Update(.025f);
if(!logs.Contains("LOCAL_PAGE_NAVIGATION_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LOCAL_PAGE_NAVIGATION_OK");
var helper=typeof(LuaXRuntime).Assembly.GetType("BullerStudio.Services.LocalPageLayout")??throw new Exception("Missing page selector.");
var wrap=helper.GetMethod("WrapZeroBased")!;
if((int)wrap.Invoke(null,[-7d,3])! != 3 || (int)wrap.Invoke(null,[1e100,3])! is <1 or >3 || (int)wrap.Invoke(null,[0d,0])! != 0)
    throw new Exception("Wrapped page index bounds mismatch.");
Console.WriteLine("LOCAL_PAGE_INDEX_MATH_OK");

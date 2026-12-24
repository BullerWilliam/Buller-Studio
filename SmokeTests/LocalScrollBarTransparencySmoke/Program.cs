using BullerStudio.Models;
using BullerStudio.Services;

var project=new GameProject();
var bar=new SceneNode {Type="ScrollingFrame",Name="Scroll"};
bar.Children.Add(new SceneNode {Type="Folder",Name="ScrollBarImageTransparency"});
project.Gui.Children[0].Children.Add(bar);
var script=new GameScript {Source="""
local s=game.StarterGui.ScreenGui.Scroll
assert(s.ScrollBarImageTransparency==0,"missing ScrollBarImageTransparency")
assert(s:FindFirstChild("ScrollBarImageTransparency")~=nil)
local count=0
s:GetPropertyChangedSignal("ScrollBarImageTransparency"):Connect(function(...) assert(select("#",...)==0); count=count+1 end)
s.ScrollBarImageTransparency=.5
s.ScrollBarImageTransparency=.5
assert(s:GetProperty("ScrollBarImageTransparency")==.5)
assert(not pcall(function() s.ScrollBarImageTransparency="x" end))
assert(not pcall(function() s.ScrollBarImageTransparency=0/0 end))
local clone=s:Clone()
assert(clone.ScrollBarImageTransparency==.5)
s:SetProperty("ScrollBarImageTransparency",2)
assert(s.ScrollBarImageTransparency==1)
s:SetProperty("ScrollBarImageTransparency",.25)
task.wait(.05)
assert(count==3)
print("LOCAL_SCROLLBAR_TRANSPARENCY_OK")
"""};
project.Scripts.Add(script);
var logs=new List<string>();
var runtime=new LuaXRuntime(project,output:logs.Add);
runtime.Run(script.Id);
for(int i=0;i<15;i++)runtime.Update(.025f);
if(!logs.Contains("LOCAL_SCROLLBAR_TRANSPARENCY_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LOCAL_SCROLLBAR_TRANSPARENCY_OK");

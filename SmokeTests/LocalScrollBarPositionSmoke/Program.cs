using BullerStudio.Models;
using BullerStudio.Services;

var project=new GameProject();
var frame=new SceneNode {Type="ScrollingFrame",Name="Scroller"};
frame.Children.Add(new SceneNode {Type="Folder",Name="VerticalScrollBarPosition"});
project.Gui.Children[0].Children.Add(frame);
var script=new GameScript {Source="""
local s=game.StarterGui.ScreenGui.Scroller
assert(s.VerticalScrollBarPosition=="Right","missing VerticalScrollBarPosition default")
assert(s:FindFirstChild("VerticalScrollBarPosition")~=nil)
local count=0
s:GetPropertyChangedSignal("VerticalScrollBarPosition"):Connect(function(...) assert(select("#",...)==0); count=count+1 end)
s.VerticalScrollBarPosition=Enum.VerticalScrollBarPosition.Left
s.VerticalScrollBarPosition=Enum.VerticalScrollBarPosition.Left
assert(s:GetProperty("VerticalScrollBarPosition")=="Left")
assert(not pcall(function() s.VerticalScrollBarPosition="bad" end))
local clone=s:Clone()
assert(clone.VerticalScrollBarPosition=="Left")
s:SetProperty("VerticalScrollBarPosition",Enum.VerticalScrollBarPosition.Right)
assert(s.VerticalScrollBarPosition=="Right")
task.wait(.05)
assert(count==2)
print("LOCAL_SCROLLBAR_POSITION_OK")
"""};
project.Scripts.Add(script);
var logs=new List<string>();
var runtime=new LuaXRuntime(project,output:logs.Add);
runtime.Run(script.Id);
for(int i=0;i<15;i++)runtime.Update(.025f);
if(!logs.Contains("LOCAL_SCROLLBAR_POSITION_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LOCAL_SCROLLBAR_POSITION_OK");

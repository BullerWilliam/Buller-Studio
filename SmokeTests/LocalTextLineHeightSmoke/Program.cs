using BullerStudio.Models;
using BullerStudio.Services;

var project=new GameProject();
var label=new SceneNode {Type="TextLabel",Name="Label",Text="First\nSecond"};
var button=new SceneNode {Type="TextButton",Name="Button"};
label.Children.Add(new SceneNode {Type="Folder",Name="LineHeight"});
project.Gui.Children[0].Children.AddRange([label,button]);
var script=new GameScript {Source="""
local l,b=game.StarterGui.ScreenGui.Label,game.StarterGui.ScreenGui.Button
assert(l.LineHeight==1 and b.LineHeight==1,"missing LineHeight defaults")
assert(l:FindFirstChild("LineHeight")~=nil)
local count=0
l:GetPropertyChangedSignal("LineHeight"):Connect(function(...) assert(select("#",...)==0); count=count+1 end)
l.LineHeight=2
l.LineHeight=2
assert(l.LineHeight==2)
assert(not pcall(function() l.LineHeight="2" end))
assert(not pcall(function() l.LineHeight=0/0 end))
local clone=l:Clone()
assert(clone.LineHeight==2 and clone.Text==l.Text)
l:SetProperty("LineHeight",4)
assert(l:GetProperty("LineHeight")==3)
b.LineHeight=.25
assert(b.LineHeight==1)
task.wait(.05)
assert(count==2)
print("LOCAL_TEXT_LINE_HEIGHT_OK")
"""};
project.Scripts.Add(script);
var logs=new List<string>();
var runtime=new LuaXRuntime(project,output:logs.Add);
runtime.Run(script.Id);
for(int i=0;i<15;i++)runtime.Update(.025f);
if(!logs.Contains("LOCAL_TEXT_LINE_HEIGHT_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LOCAL_TEXT_LINE_HEIGHT_OK");

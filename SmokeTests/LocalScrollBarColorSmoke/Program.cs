using BullerStudio.Models;
using BullerStudio.Services;

var project=new GameProject();
var bar=new SceneNode {Type="ScrollingFrame",Name="Scroll",ScrollBarImageTransparency=.5f};
bar.Children.Add(new SceneNode {Type="Folder",Name="ScrollBarImageColor3"});
project.Gui.Children[0].Children.Add(bar);
var script=new GameScript {Source="""
local s=game.StarterGui.ScreenGui.Scroll
assert(typeof(s.ScrollBarImageColor3)=="Color3" and s.ScrollBarImageColor3==Color3.new(1,1,1),"missing ScrollBarImageColor3")
assert(s:FindFirstChild("ScrollBarImageColor3")~=nil)
local count=0
s:GetPropertyChangedSignal("ScrollBarImageColor3"):Connect(function(...) assert(select("#",...)==0); count=count+1 end)
s.ScrollBarImageColor3=Color3.fromRGB(100,50,200)
s.ScrollBarImageColor3=Color3.fromRGB(100,50,200)
assert(math.abs(s:GetProperty("ScrollBarImageColor3").R-100/255)<.001)
assert(not pcall(function() s.ScrollBarImageColor3="red" end))
local clone=s:Clone()
assert(clone.ScrollBarImageColor3==s.ScrollBarImageColor3 and clone.ScrollBarImageTransparency==.5)
s:SetProperty("ScrollBarImageColor3",Color3.new(1,0,0))
assert(s.ScrollBarImageColor3==Color3.new(1,0,0) and s.ScrollBarImageTransparency==.5)
task.wait(.05)
assert(count==2)
print("LOCAL_SCROLLBAR_COLOR_OK")
"""};
project.Scripts.Add(script);
var logs=new List<string>();
var runtime=new LuaXRuntime(project,output:logs.Add);
runtime.Run(script.Id);
for(int i=0;i<15;i++)runtime.Update(.025f);
if(!logs.Contains("LOCAL_SCROLLBAR_COLOR_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LOCAL_SCROLLBAR_COLOR_OK");

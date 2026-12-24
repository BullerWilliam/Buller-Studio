using BullerStudio.Models;
using BullerStudio.Services;

var project=new GameProject();
var box=new SceneNode {Type="TextBox",Name="Box",PlaceholderText="Hint"};
box.Children.Add(new SceneNode {Type="Folder",Name="PlaceholderColor3"});
project.Gui.Children[0].Children.Add(box);
var script=new GameScript {Source="""
local b=game.StarterGui.ScreenGui.Box
assert(typeof(b.PlaceholderColor3)=="Color3","missing PlaceholderColor3")
assert(b:FindFirstChild("PlaceholderColor3")~=nil)
local count=0
b:GetPropertyChangedSignal("PlaceholderColor3"):Connect(function(...) assert(select("#",...)==0); count=count+1 end)
b.PlaceholderColor3=Color3.fromRGB(100,50,200)
b.PlaceholderColor3=Color3.fromRGB(100,50,200)
assert(math.abs(b.PlaceholderColor3.R-100/255)<.001 and math.abs(b.PlaceholderColor3.B-200/255)<.001)
assert(not pcall(function() b.PlaceholderColor3="red" end))
local clone=b:Clone()
assert(math.abs(clone.PlaceholderColor3.G-50/255)<.001 and clone.PlaceholderText=="Hint")
b:SetProperty("PlaceholderColor3",Color3.fromRGB(255,0,0))
assert(b:GetProperty("PlaceholderColor3").R==1 and b.PlaceholderColor3.G==0)
assert(b.TextColor3.R==1 and b.TextColor3.G==1 and b.PlaceholderText=="Hint")
task.wait(.05)
assert(count==2)
print("LOCAL_PLACEHOLDER_COLOR_OK")
"""};
project.Scripts.Add(script);
var logs=new List<string>();
var runtime=new LuaXRuntime(project,output:logs.Add);
runtime.Run(script.Id);
for(int i=0;i<15;i++)runtime.Update(.025f);
if(!logs.Contains("LOCAL_PLACEHOLDER_COLOR_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LOCAL_PLACEHOLDER_COLOR_OK");

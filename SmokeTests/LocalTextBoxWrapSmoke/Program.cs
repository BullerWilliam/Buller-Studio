using BullerStudio.Models;
using BullerStudio.Services;

var project=new GameProject();
var box=new SceneNode {Type="TextBox",Name="Box"};
box.Children.Add(new SceneNode {Type="Folder",Name="TextWrapped"});
project.Gui.Children[0].Children.Add(box);
var script=new GameScript {Source="""
local t=game.StarterGui.ScreenGui.Box
assert(t.TextWrapped==false and t.MultiLine==false,"missing TextBox.TextWrapped")
assert(t:FindFirstChild("TextWrapped")~=nil)
local count=0
t:GetPropertyChangedSignal("TextWrapped"):Connect(function(...) assert(select("#",...)==0); count=count+1 end)
t.TextWrapped=true
t.TextWrapped=true
assert(t.TextWrapped==true and t.MultiLine==false and t:GetProperty("TextWrapped")==true)
assert(not pcall(function() t.TextWrapped="true" end))
local clone=t:Clone()
assert(clone.TextWrapped==true)
t:SetProperty("TextWrapped",false)
t.MultiLine=true
assert(t.TextWrapped==false and t.MultiLine==true)
t:SetProperty("TextWrapped",true)
task.wait(.05)
assert(count==3)
print("LOCAL_TEXTBOX_WRAP_OK")
"""};
project.Scripts.Add(script);
var logs=new List<string>();
var runtime=new LuaXRuntime(project,output:logs.Add);
runtime.Run(script.Id);
for(int i=0;i<15;i++)runtime.Update(.025f);
if(!logs.Contains("LOCAL_TEXTBOX_WRAP_OK") || !box.TextWrapped || !box.MultiLine)throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LOCAL_TEXTBOX_WRAP_OK");

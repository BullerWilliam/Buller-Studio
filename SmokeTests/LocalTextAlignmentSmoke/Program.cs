using BullerStudio.Models;
using BullerStudio.Services;

var project=new GameProject();
var label=new SceneNode {Type="TextLabel",Name="Label"};
var button=new SceneNode {Type="TextButton",Name="Button"};
var box=new SceneNode {Type="TextBox",Name="Box"};
label.Children.Add(new SceneNode {Type="Folder",Name="TextXAlignment"});
project.Gui.Children[0].Children.AddRange([label,button,box]);
var script=new GameScript {Source="""
local g=game.StarterGui.ScreenGui
local l,b,t=g.Label,g.Button,g.Box
assert(l.TextXAlignment=="Center" and l.TextYAlignment=="Center","missing text alignment defaults")
assert(b.TextXAlignment=="Center" and t.TextYAlignment=="Center")
assert(l:FindFirstChild("TextXAlignment")~=nil)
assert(not pcall(function() l.TextXAlignment="Bogus" end))
local changes=0
l:GetPropertyChangedSignal("TextXAlignment"):Connect(function(...) assert(select("#",...)==0); changes=changes+1 end)
l.TextXAlignment=Enum.TextXAlignment.Left
l.TextXAlignment=Enum.TextXAlignment.Left
l.TextYAlignment=Enum.TextYAlignment.Top
b:SetProperty("TextXAlignment",Enum.TextXAlignment.Right)
b.TextYAlignment=Enum.TextYAlignment.Bottom
t.TextXAlignment=Enum.TextXAlignment.Right
t:SetProperty("TextYAlignment",Enum.TextYAlignment.Top)
assert(l.TextXAlignment=="Left" and l.TextYAlignment=="Top" and b.TextXAlignment=="Right" and b.TextYAlignment=="Bottom")
assert(t.TextXAlignment=="Right" and t:GetProperty("TextYAlignment")=="Top")
local copy=b:Clone()
assert(copy.TextXAlignment=="Right" and copy.TextYAlignment=="Bottom")
task.wait(.05)
assert(changes==1)
print("LOCAL_TEXT_ALIGNMENT_OK")
"""};
project.Scripts.Add(script);
var logs=new List<string>();
var runtime=new LuaXRuntime(project,output:logs.Add);
runtime.Run(script.Id);
for(int i=0;i<15;i++)runtime.Update(.025f);
if(!logs.Contains("LOCAL_TEXT_ALIGNMENT_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LOCAL_TEXT_ALIGNMENT_OK");

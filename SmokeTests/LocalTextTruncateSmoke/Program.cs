using BullerStudio.Models;
using BullerStudio.Services;

var project=new GameProject();
var label=new SceneNode {Type="TextLabel",Name="Label",Text="A long sentence with many words."};
var button=new SceneNode {Type="TextButton",Name="Button"};
label.Children.Add(new SceneNode {Type="Folder",Name="TextTruncate"});
project.Gui.Children[0].Children.AddRange([label,button]);
var script=new GameScript {Source="""
local l,b=game.StarterGui.ScreenGui.Label,game.StarterGui.ScreenGui.Button
assert(l.TextTruncate=="None" and b.TextTruncate=="None","missing TextTruncate defaults")
assert(l:FindFirstChild("TextTruncate")~=nil)
local count=0
l:GetPropertyChangedSignal("TextTruncate"):Connect(function(...) assert(select("#",...)==0); count=count+1 end)
l.TextTruncate=Enum.TextTruncate.AtEnd
l.TextTruncate=Enum.TextTruncate.AtEnd
assert(l.TextTruncate=="AtEnd")
assert(not pcall(function() l.TextTruncate="BAD" end))
local clone=l:Clone()
assert(clone.TextTruncate=="AtEnd" and clone.Text==l.Text)
l:SetProperty("TextTruncate",Enum.TextTruncate.SplitWord)
assert(l:GetProperty("TextTruncate")=="SplitWord")
assert(l.Text=="A long sentence with many words.")
b.TextTruncate=Enum.TextTruncate.AtEnd
task.wait(.05)
assert(count==2)
print("LOCAL_TEXT_TRUNCATE_OK")
"""};
project.Scripts.Add(script);
var logs=new List<string>();
var runtime=new LuaXRuntime(project,output:logs.Add);
runtime.Run(script.Id);
for(int i=0;i<15;i++)runtime.Update(.025f);
if(!logs.Contains("LOCAL_TEXT_TRUNCATE_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LOCAL_TEXT_TRUNCATE_OK");

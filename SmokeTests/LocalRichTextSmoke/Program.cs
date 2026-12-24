using BullerStudio.Models;
using BullerStudio.Services;

var project=new GameProject();
var label=new SceneNode {Type="TextLabel",Name="Label",Text="<b>Hello</b><br/>&lt;world&gt;"};
var button=new SceneNode {Type="TextButton",Name="Button"};
label.Children.Add(new SceneNode {Type="Folder",Name="ContentText"});
project.Gui.Children[0].Children.AddRange([label,button]);
var script=new GameScript {Source="""
local g=game.StarterGui.ScreenGui
local l,b=g.Label,g.Button
assert(l.RichText==false and b.RichText==false and l.ContentText==l.Text,"missing RichText defaults")
local changes=0
l:GetPropertyChangedSignal("RichText"):Connect(function(...) assert(select("#",...)==0); changes=changes+1 end)
l.RichText=true
l.RichText=true
assert(l.ContentText=="Hello\n<world>" and l:FindFirstChild("ContentText")~=nil)
assert(not pcall(function() l.RichText="bad" end))
assert(not pcall(function() l.ContentText="bad" end))
local clone=l:Clone()
assert(clone.RichText and clone.ContentText==l.ContentText)
l:SetProperty("RichText",false)
assert(l.ContentText==l.Text and l:GetProperty("RichText")==false)
b.Text="<i><u>A</u></i><!-- hidden --><font color='#FF0000'>B</font>"
b.RichText=true
assert(b.ContentText=="AB")
b.Text="<b>broken"
assert(b.ContentText==b.Text)
task.wait(.05)
assert(changes==2)
local contentChanges=0
b:GetPropertyChangedSignal("ContentText"):Connect(function(...) assert(select("#",...)==0); contentChanges=contentChanges+1 end)
b:SetProperty("Text","<b>new</b>")
assert(b.ContentText=="new")
task.wait(.05)
b.Text="<i>next</i>"
task.wait(.05)
assert(b.ContentText=="next" and contentChanges==2)
b.Text="<font color='rgb(1,2,3)'>X</font>"
assert(b.ContentText=="X")
b.Text="<!DOCTYPE x [<!ENTITY x SYSTEM 'file:///does-not-exist'>]><b>&x;</b>"
assert(b.ContentText==b.Text)
print("LOCAL_RICH_TEXT_OK")
"""};
project.Scripts.Add(script);
var logs=new List<string>();
var runtime=new LuaXRuntime(project,output:logs.Add);
runtime.Run(script.Id);
for(int i=0;i<30;i++)runtime.Update(.025f);
if(!logs.Contains("LOCAL_RICH_TEXT_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LOCAL_RICH_TEXT_OK");

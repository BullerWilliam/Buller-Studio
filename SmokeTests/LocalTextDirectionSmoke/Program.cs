using BullerStudio.Models;
using BullerStudio.Services;

var project=new GameProject();
var label=new SceneNode {Type="TextLabel",Name="Label",Text="مرحبا"};
var button=new SceneNode {Type="TextButton",Name="Button"};
var box=new SceneNode {Type="TextBox",Name="Box"};
label.Children.Add(new SceneNode {Type="Folder",Name="TextDirection"});
project.Gui.Children[0].Children.AddRange([label,button,box]);
var script=new GameScript {Source="""
local g=game.StarterGui.ScreenGui
local l,b,t=g.Label,g.Button,g.Box
assert(l.TextDirection=="Auto" and b.TextDirection=="Auto" and t.TextDirection=="Auto","missing TextDirection defaults")
assert(l:FindFirstChild("TextDirection")~=nil)
local count=0
l:GetPropertyChangedSignal("TextDirection"):Connect(function(...) assert(select("#",...)==0); count=count+1 end)
l.TextDirection=Enum.TextDirection.RightToLeft
l.TextDirection=Enum.TextDirection.RightToLeft
assert(l:GetProperty("TextDirection")=="RightToLeft")
assert(not pcall(function() l.TextDirection="bad" end))
local clone=l:Clone()
assert(clone.TextDirection=="RightToLeft" and clone.Text==l.Text)
l:SetProperty("TextDirection",Enum.TextDirection.LeftToRight)
b.TextDirection=Enum.TextDirection.RightToLeft
t.TextDirection=Enum.TextDirection.LeftToRight
assert(l.TextDirection=="LeftToRight" and b.TextDirection=="RightToLeft" and t.TextDirection=="LeftToRight")
task.wait(.05)
assert(count==2)
print("LOCAL_TEXT_DIRECTION_OK")
"""};
project.Scripts.Add(script);
var logs=new List<string>();
var runtime=new LuaXRuntime(project,output:logs.Add);
runtime.Run(script.Id);
for(int i=0;i<15;i++)runtime.Update(.025f);
if(!logs.Contains("LOCAL_TEXT_DIRECTION_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LOCAL_TEXT_DIRECTION_OK");
var resolve=typeof(LuaXRuntime).Assembly.GetType("BullerStudio.Services.LocalGuiTextDirection")?.GetMethod("IsRightToLeft")??throw new Exception("Missing direction resolver.");
void Check(string mode,string value,bool expected)
{
    if((bool)resolve.Invoke(null,[mode,value])! != expected)throw new Exception("Text base direction mismatch: "+value);
}
Check("Auto","123 👋 שלום",true);
Check("Auto","... مرحبا",true);
Check("Auto","ABC שלום",false);
Check("Auto","١٢٣",false);
Check("Auto","\u200FABC",true);
Check("Auto","\u200Eשלום",false);
Check("Auto","\u2067שלום\u2069ABC",false);
Check("Auto","\U0001E900",true);
Check("RightToLeft","ABC",true);
Check("LeftToRight","مرحبا",false);
Console.WriteLine("LOCAL_TEXT_DIRECTION_RESOLVE_OK");

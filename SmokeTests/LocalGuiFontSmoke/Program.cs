using BullerStudio.Models;
using BullerStudio.Services;

var project=new GameProject();
var label=new SceneNode {Type="TextLabel",Name="Label"};
var button=new SceneNode {Type="TextButton",Name="Button"};
var box=new SceneNode {Type="TextBox",Name="Box"};
label.Children.Add(new SceneNode {Type="Folder",Name="FontFace"});
project.Gui.Children[0].Children.AddRange([label,button,box]);
var script=new GameScript {Source="""
local g=game.StarterGui.ScreenGui
local l,b,t=g.Label,g.Button,g.Box
assert(l.Font=="SourceSans" and typeof(l.FontFace)=="Font","missing local GUI fonts")
assert(l:FindFirstChild("FontFace")~=nil, "assert 14")
local fonts,faces=0,0
l:GetPropertyChangedSignal("Font"):Connect(function(...) assert(select("#",...)==0); fonts=fonts+1 end)
l:GetPropertyChangedSignal("FontFace"):Connect(function(...) assert(select("#",...)==0); faces=faces+1 end)
l.Font=Enum.Font.Code
assert(l.Font=="Code" and l.FontFace.Family=="rbxasset://fonts/families/Inconsolata.json", "assert 19")
l.Font=Enum.Font.Code
l.FontFace=Font.fromName("RobotoMono",Enum.FontWeight.Bold,Enum.FontStyle.Italic)
assert(l.Font==Enum.Font.Unknown and l.FontFace.Weight=="Bold" and l.FontFace.Style=="Italic", "assert 22")
local copy=l.FontFace
copy.Weight=Enum.FontWeight.Light
assert(l.FontFace.Weight=="Bold", "assert 25")
local cloned=l:Clone()
assert(cloned.FontFace.Family==l.FontFace.Family and cloned.FontFace.Weight==l.FontFace.Weight and cloned.FontFace.Style==l.FontFace.Style,"clone face fields")
assert(cloned.FontFace==l.FontFace, "assert 26")
assert(Font.fromName("RobotoMono",Enum.FontWeight.Bold,Enum.FontStyle.Italic)==l.FontFace,"separate Font value equality")
b:SetProperty("Font",Enum.Font.FredokaOne)
assert(b.FontFace.Family=="rbxasset://fonts/families/FredokaOne.json", "assert 28")
t.FontFace=Font.fromEnum(Enum.Font.SourceSansItalic)
assert(t.Font=="SourceSansItalic" and t:GetProperty("FontFace").Style=="Italic", "assert 30")
assert(not pcall(function() l.Font=Enum.Font.Unknown end), "assert 31")
assert(not pcall(function() l.FontFace=Font.fromId(12345) end), "assert 32")
assert(not pcall(function() l.FontFace={Family="rbxasset://fonts/families/Arial.json"} end), "assert 33")
task.wait(.05)
assert(fonts==2 and faces==2, "assert 35")
print("LOCAL_GUI_FONT_OK")
"""};
project.Scripts.Add(script);
var logs=new List<string>();
var runtime=new LuaXRuntime(project,output:logs.Add);
runtime.Run(script.Id);
for(int i=0;i<15;i++)runtime.Update(.025f);
if(!logs.Contains("LOCAL_GUI_FONT_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LOCAL_GUI_FONT_OK");

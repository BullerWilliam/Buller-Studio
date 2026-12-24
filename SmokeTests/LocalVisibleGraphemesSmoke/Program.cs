using BullerStudio.Models;
using BullerStudio.Services;

var project=new GameProject();
var label=new SceneNode {Type="TextLabel",Name="Label",Text="<b>A👨‍👩‍👧‍👦</b>éZ",GuiRichText=true};
var button=new SceneNode {Type="TextButton",Name="Button"};
label.Children.Add(new SceneNode {Type="Folder",Name="MaxVisibleGraphemes"});
project.Gui.Children[0].Children.AddRange([label,button]);
var script=new GameScript {Source="""
local g=game.StarterGui.ScreenGui
local l,b=g.Label,g.Button
assert(l.MaxVisibleGraphemes==-1 and b.MaxVisibleGraphemes==-1,"missing MaxVisibleGraphemes default")
assert(l:FindFirstChild("MaxVisibleGraphemes")~=nil)
local count=0
l:GetPropertyChangedSignal("MaxVisibleGraphemes"):Connect(function(...) assert(select("#",...)==0); count=count+1 end)
l.MaxVisibleGraphemes=2
l.MaxVisibleGraphemes=2
assert(l:GetProperty("MaxVisibleGraphemes")==2 and l.ContentText=="A👨‍👩‍👧‍👦éZ")
assert(not pcall(function() l.MaxVisibleGraphemes=-2 end))
assert(not pcall(function() l.MaxVisibleGraphemes=1.5 end))
assert(not pcall(function() l.MaxVisibleGraphemes=math.huge end))
local clone=l:Clone()
assert(clone.MaxVisibleGraphemes==2 and clone.Text==l.Text)
l:SetProperty("MaxVisibleGraphemes",0)
b.MaxVisibleGraphemes=6
assert(l.MaxVisibleGraphemes==0 and b.MaxVisibleGraphemes==6)
l.MaxVisibleGraphemes=-1
task.wait(.05)
assert(count==3)
print("LOCAL_VISIBLE_GRAPHEMES_OK")
"""};
project.Scripts.Add(script);
var logs=new List<string>();
var runtime=new LuaXRuntime(project,output:logs.Add);
runtime.Run(script.Id);
for(int i=0;i<15;i++)runtime.Update(.025f);
if(!logs.Contains("LOCAL_VISIBLE_GRAPHEMES_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LOCAL_VISIBLE_GRAPHEMES_OK");
var helper=typeof(LuaXRuntime).Assembly.GetType("BullerStudio.Services.LocalVisibleGraphemes")?.GetMethod("VisibleLength")
    ??throw new Exception("Missing grapheme boundary helper.");
void Check(string text,int limit,int expected)
{
    if((int)helper.Invoke(null,[text,limit])! != expected)throw new Exception("Incorrect grapheme boundary: "+text);
}
Check("A👨‍👩‍👧‍👦éZ",2,"A👨‍👩‍👧‍👦".Length);
Check("éZ",1,2);
Check("🇩🇰x",1,4);
Check("👍🏽x",1,4);
Check("\r\nX",1,2);
Check("a",0,0);
Check("a",-1,1);
Check("a",999,1);
Check("",1,0);
Console.WriteLine("LOCAL_GRAPHEME_BOUNDARIES_OK");

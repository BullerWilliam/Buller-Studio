using BullerStudio.Models;
using BullerStudio.Services;

var project=new GameProject();
var label=new SceneNode {Type="TextLabel",Name="Label"};
var button=new SceneNode {Type="TextButton",Name="Button"};
var box=new SceneNode {Type="TextBox",Name="Box"};
label.Children.Add(new SceneNode {Type="Folder",Name="TextStrokeColor3"});
project.Gui.Children[0].Children.AddRange([label,button,box]);
var script=new GameScript {Source="""
local g=game.StarterGui.ScreenGui
local l,b,t=g.Label,g.Button,g.Box
assert(l.TextStrokeColor3==Color3.new(0,0,0) and l.TextStrokeTransparency==1,"missing native text stroke properties")
assert(b.TextStrokeTransparency==1 and t.TextStrokeTransparency==1)
assert(l:FindFirstChild("TextStrokeColor3")~=nil)
local colors,transparencies=0,0
l:GetPropertyChangedSignal("TextStrokeColor3"):Connect(function(...) assert(select("#",...)==0); colors=colors+1 end)
l:GetPropertyChangedSignal("TextStrokeTransparency"):Connect(function(...) assert(select("#",...)==0); transparencies=transparencies+1 end)
l.TextStrokeColor3=Color3.fromRGB(255,0,0)
l.TextStrokeColor3=Color3.fromRGB(255,0,0)
l:SetProperty("TextStrokeTransparency",.5)
l.TextStrokeTransparency=.5
assert(l:GetProperty("TextStrokeColor3")==Color3.new(1,0,0) and l.TextStrokeTransparency==.5)
b.TextStrokeColor3=Color3.new(0,1,0)
b.TextStrokeTransparency=-1
assert(b.TextStrokeTransparency==0)
t:SetProperty("TextStrokeColor3",Color3.new(0,0,1))
t.TextStrokeTransparency=2
assert(t.TextStrokeTransparency==1)
assert(not pcall(function() l.TextStrokeColor3="red" end))
assert(not pcall(function() l.TextStrokeTransparency="0" end))
local copy=l:Clone()
assert(copy.TextStrokeColor3==l.TextStrokeColor3 and copy.TextStrokeTransparency==.5)
task.wait(.05)
assert(colors==1 and transparencies==1)
print("LOCAL_TEXT_STROKE_OK")
"""};
project.Scripts.Add(script);
var logs=new List<string>();
var runtime=new LuaXRuntime(project,output:logs.Add);
runtime.Run(script.Id);
for(int i=0;i<15;i++)runtime.Update(.025f);
if(!logs.Contains("LOCAL_TEXT_STROKE_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LOCAL_TEXT_STROKE_OK");
var style=typeof(LuaXRuntime).Assembly.GetType("BullerStudio.Services.LocalTextStrokeStyle")??throw new Exception("Missing stroke rendering helper.");
var build=style.GetMethod("CreateRenderStroke")??throw new Exception("Missing outline conversion.");
SceneNode? Stroke(SceneNode node)=>build.Invoke(null,[node]) as SceneNode;
var generated=Stroke(label);
if(generated is null||generated.StrokeColor!="#FF0000"||Math.Abs(generated.Transparency-.0625f)>.000001f
    ||generated.StrokeThickness!=2||generated.StrokeApplyMode!="Contextual"||label.Children.Count!=1)
    throw new Exception("Legacy outline compositing or tree isolation mismatch.");
if(Stroke(button) is not {Transparency:0}||Stroke(box) is not null||Stroke(new SceneNode {Type="Frame"}) is not null)
    throw new Exception("Legacy outline visibility mismatch.");
Console.WriteLine("LOCAL_TEXT_STROKE_RENDER_STYLE_OK");

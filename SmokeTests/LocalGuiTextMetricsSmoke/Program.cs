using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
var player=new SceneNode {Type="Player",Name="LocalPlayer"};
var pg=new SceneNode {Type="PlayerGui",Name="PlayerGui"};
var screen=new SceneNode {Type="ScreenGui",Name="Screen"};
var label=new SceneNode {Type="TextLabel",Name="Label",Text="Hi",Size=[30,20,0]};
label.Children.Add(new SceneNode {Type="Folder",Name="TextBounds"});
var box=new SceneNode {Type="TextBox",Name="Input",Text="Box",Size=[50,20,0]};
var button=new SceneNode {Type="TextButton",Name="Button",Text="Button",Size=[60,20,0]};
screen.Children.AddRange([label,box,button]);
pg.Children.Add(screen);
player.Children.Add(pg);
scene.Players.Children.Add(player);
var script=new GameScript {Source="""
local g=game.Players.LocalPlayer.PlayerGui.Screen
local l=g.Label
assert(typeof(l.TextBounds)=="Vector2","missing rendered text metrics")
assert(l.TextBounds==Vector2.new(10,10) and l.TextFits)
assert(l:GetProperty("TextBounds")==l.TextBounds and l:GetProperty("TextFits"))
assert(g.Input.TextBounds==Vector2.new(15,10) and g.Input.TextFits)
assert(g.Button.TextBounds==Vector2.new(30,10) and g.Button.TextFits)
assert(l:FindFirstChild("TextBounds")~=nil)
assert(not pcall(function() l.TextBounds=Vector2.zero end))
assert(not pcall(function() l:SetProperty("TextFits",false) end))
l.Text="A much longer string"
assert(l.TextBounds.X==100 and not l.TextFits)
l.Size=UDim2.fromOffset(150,20)
assert(l.TextFits)
l.Visible=false
assert(l.TextBounds==Vector2.zero and not l.TextFits)
l.Visible=true
l.Text=""
assert(l.TextBounds==Vector2.zero and l.TextFits)
l:Destroy()
assert(l.TextBounds==Vector2.zero and not l.TextFits)
print("LOCAL_GUI_TEXT_METRICS_OK")
"""};
scene.Scripts.Add(script);
var logs=new List<string>();
var runtime=new LuaXRuntime(scene,output:logs.Add);
Func<SceneNode,(double,double,bool)> provider=node=>
{
    var width=node.Text.Length*5;
    var height=width==0?0:10;
    return (width,height,width<=node.Size[0] && height<=node.Size[1]);
};
typeof(LuaXRuntime).GetMethod("SetLocalGuiTextMetricsProvider")?.Invoke(runtime,[provider]);
runtime.Run(script.Id);
if(!logs.Contains("LOCAL_GUI_TEXT_METRICS_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LOCAL_GUI_TEXT_METRICS_OK");

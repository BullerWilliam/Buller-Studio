using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
var player=new SceneNode {Type="Player",Name="LocalPlayer"};
var pg=new SceneNode {Type="PlayerGui",Name="PlayerGui"};
var screen=new SceneNode {Type="ScreenGui",Name="Screen"};
var scroll=new SceneNode {Type="ScrollingFrame",Name="Scroll",CanvasSize=[200,300,0]};
scroll.Children.Add(new SceneNode {Type="Folder",Name="AbsoluteWindowSize"});
screen.Children.Add(scroll);
pg.Children.Add(screen);
player.Children.Add(pg);
scene.Players.Children.Add(player);
var script=new GameScript {Source="""
local s=game.Players.LocalPlayer.PlayerGui.Screen.Scroll
assert(typeof(s.AbsoluteCanvasSize)=="Vector2","missing scroll geometry")
assert(s.AbsoluteCanvasSize==Vector2.new(200,300))
assert(s.AbsoluteWindowSize==Vector2.new(70,80))
assert(s:GetProperty("AbsoluteWindowSize")==s.AbsoluteWindowSize)
assert(s:FindFirstChild("AbsoluteWindowSize")~=nil and s.AbsoluteWindowSize==Vector2.new(70,80))
assert(not pcall(function() s.AbsoluteCanvasSize=Vector2.new(1,1) end))
assert(not pcall(function() s:SetProperty("AbsoluteWindowSize",Vector2.new(1,1)) end))
s.CanvasSize=UDim2.fromOffset(500,600)
assert(s.AbsoluteCanvasSize==Vector2.new(500,600))
s.Visible=false
assert(s.AbsoluteCanvasSize==Vector2.zero and s.AbsoluteWindowSize==Vector2.zero)
s.Visible=true
assert(s.AbsoluteWindowSize==Vector2.new(70,80))
s:Destroy()
assert(s.AbsoluteCanvasSize==Vector2.zero and s.AbsoluteWindowSize==Vector2.zero)
print("LOCAL_SCROLL_GEOMETRY_OK")
"""};
scene.Scripts.Add(script);
var logs=new List<string>();
var runtime=new LuaXRuntime(scene,output:logs.Add);
Func<SceneNode,double[]> provider=node=>node==scroll?[node.CanvasSize[0],node.CanvasSize[1],70,80]:throw new Exception("Unexpected GUI node");
typeof(LuaXRuntime).GetMethod("SetLocalGuiScrollGeometryProvider")?.Invoke(runtime,[provider]);
runtime.Run(script.Id);
if(!logs.Contains("LOCAL_SCROLL_GEOMETRY_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LOCAL_SCROLL_GEOMETRY_OK");

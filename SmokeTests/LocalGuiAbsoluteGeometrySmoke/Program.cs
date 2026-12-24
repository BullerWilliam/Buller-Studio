using BullerStudio.Models;
using BullerStudio.Services;

var project=new GameProject();
var local=new SceneNode {Type="Player",Name="LocalPlayer"};
var gui=new SceneNode {Type="PlayerGui",Name="PlayerGui"};
var screen=new SceneNode {Type="ScreenGui",Name="Screen"};
var frame=new SceneNode {Type="Frame",Name="Frame",Position=[40,50,0]};
var child=new SceneNode {Type="Folder",Name="AbsoluteSize"};
frame.Children.Add(child);
screen.Children.Add(frame);
gui.Children.Add(screen);
local.Children.Add(gui);
project.Players.Children.Add(local);
var template=new SceneNode {Type="Frame",Name="Template"};
project.Gui.Children[0].Children.Add(template);
var script=new GameScript {Source="""
local g=game.Players.LocalPlayer.PlayerGui.Screen
local f=g.Frame
assert(typeof(f.AbsolutePosition)=="Vector2","missing absolute GUI geometry")
assert(f.AbsolutePosition==Vector2.new(40,50) and f.AbsoluteSize==Vector2.new(100,80),"geometry check 1")
assert(f:GetProperty("AbsoluteSize")==f.AbsoluteSize,"geometry check 2")
assert(g.AbsolutePosition==Vector2.new(0,0) and g.AbsoluteSize==Vector2.new(240,180),"geometry check 3")
assert(not pcall(function() f.AbsoluteSize=Vector2.new(0,0) end),"geometry check 4")
assert(not pcall(function() f:SetProperty("AbsolutePosition",Vector2.new(0,0)) end),"geometry check 5")
assert(f:FindFirstChild("AbsoluteSize")~=nil and f.AbsoluteSize==Vector2.new(100,80),"geometry check 6")
assert(game.StarterGui.ScreenGui.Template.AbsoluteSize==Vector2.new(0,0),"geometry check 7")
f.Visible=false
assert(f.AbsolutePosition==Vector2.new(0,0) and f.AbsoluteSize==Vector2.new(0,0),"geometry check 8")
f.Visible=true
f.Position=UDim2.fromOffset(60,70)
assert(f.AbsolutePosition==Vector2.new(60,70),"geometry check 9")
f:Destroy()
assert(f.AbsoluteSize==Vector2.new(0,0),"geometry check 10")
print("LOCAL_GUI_ABSOLUTE_GEOMETRY_OK")
"""};
project.Scripts.Add(script);
var logs=new List<string>();
var runtime=new LuaXRuntime(project,output:logs.Add);
Func<SceneNode,double[]> provider=node=>node==screen?[0,0,240,180]:node==frame?[node.Position[0],node.Position[1],100,80]:throw new Exception("Unexpected GUI node.");
typeof(LuaXRuntime).GetMethod("SetLocalGuiGeometryProvider")?.Invoke(runtime,[provider]);
runtime.Run(script.Id);
if(!logs.Contains("LOCAL_GUI_ABSOLUTE_GEOMETRY_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LOCAL_GUI_ABSOLUTE_GEOMETRY_OK");

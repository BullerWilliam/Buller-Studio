using BullerStudio.Models;
using BullerStudio.Services;

var project=new GameProject();
var local=new SceneNode {Type="Player",Name="LocalPlayer"};
var gui=new SceneNode {Type="PlayerGui",Name="PlayerGui"};
var screen=new SceneNode {Type="ScreenGui",Name="Screen"};
var frame=new SceneNode {Type="Frame",Name="Frame"};
var grid=new SceneNode {Type="UIGridLayout",Name="Grid",CellSize=[25,30]};
var listFrame=new SceneNode {Type="Frame",Name="ListFrame"};
var list=new SceneNode {Type="UIListLayout",Name="List"};
grid.Children.Add(new SceneNode {Type="Folder",Name="AbsoluteContentSize"});
frame.Children.Add(grid);
listFrame.Children.Add(list);
screen.Children.AddRange([frame,listFrame]);
gui.Children.Add(screen);
local.Children.Add(gui);
project.Players.Children.Add(local);
var template=new SceneNode {Type="UIListLayout",Name="Template"};
project.Gui.Children[0].Children.Add(template);
var script=new GameScript {Source="""
local g=game.Players.LocalPlayer.PlayerGui.Screen
local l=g.ListFrame.List
local f=g.Frame
local grid=f.Grid
assert(typeof(grid.AbsoluteContentSize)=="Vector2","missing layout geometry")
assert(grid.AbsoluteContentSize==Vector2.new(95,65), "assert 27")
assert(grid.AbsoluteCellCount==Vector2.new(3,2) and grid.AbsoluteCellSize==Vector2.new(25,30), "assert 28")
assert(l.AbsoluteContentSize==Vector2.new(85,55), "assert 29")
assert(l:GetProperty("AbsoluteContentSize")==l.AbsoluteContentSize, "assert 30")
assert(grid:FindFirstChild("AbsoluteContentSize")~=nil, "assert 31")
assert(not pcall(function() grid.AbsoluteCellCount=Vector2.new(1,1) end), "assert 32")
assert(not pcall(function() l:SetProperty("AbsoluteContentSize",Vector2.new(1,1)) end), "assert 33")
assert(game.StarterGui.ScreenGui.Template.AbsoluteContentSize==Vector2.new(0,0), "assert 34")
local changed=0
grid:GetPropertyChangedSignal("AbsoluteCellSize"):Connect(function(...) assert(select("#",...)==0); changed=changed+1 end)
grid.CellSize=UDim2.fromOffset(40,20)
assert(grid.AbsoluteCellSize==Vector2.new(40,30),"pending write was not synchronized")
assert(grid.AbsoluteCellSize==Vector2.new(40,30) and changed==0)
task.wait(.05)
assert(changed==1,"read change must fire once on next frame")
f.Visible=false
assert(grid.AbsoluteContentSize==Vector2.new(0,0), "assert 38")
f.Visible=true
grid:Destroy()
assert(grid.AbsoluteContentSize==Vector2.new(0,0), "assert 41")
print("LOCAL_GUI_LAYOUT_GEOMETRY_OK")
"""};
project.Scripts.Add(script);
var logs=new List<string>();
var runtime=new LuaXRuntime(project,output:logs.Add);
Func<SceneNode,double[]> provider=node=>node==grid?[95,65,node.CellSize[0],30,3,2]:node==list?[85,55,0,0,0,0]:throw new Exception("Unexpected GUI node.");
typeof(LuaXRuntime).GetMethod("SetLocalGuiLayoutGeometryProvider")?.Invoke(runtime,[provider]);
runtime.Run(script.Id);
for(int i=0;i<15;i++)runtime.Update(.025f);
if(!logs.Contains("LOCAL_GUI_LAYOUT_GEOMETRY_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LOCAL_GUI_LAYOUT_GEOMETRY_OK");

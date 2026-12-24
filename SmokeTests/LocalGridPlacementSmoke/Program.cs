using BullerStudio.Models;
using BullerStudio.Services;

var project=new GameProject();
var parent=new SceneNode {Type="Frame",Name="Frame"};
var grid=new SceneNode {Type="UIGridLayout",Name="Grid"};
grid.Children.Add(new SceneNode {Type="Folder",Name="StartCorner"});
parent.Children.Add(grid);
project.Gui.Children[0].Children.Add(parent);
var script=new GameScript {Source="""
local g=game.StarterGui.ScreenGui.Frame.Grid
assert(g.StartCorner=="TopLeft","missing StartCorner default")
assert(g.HorizontalAlignment=="Left" and g.VerticalAlignment=="Top" and g.SortOrder=="LayoutOrder")
assert(g:FindFirstChild("StartCorner")~=nil)
assert(not pcall(function() g.StartCorner="Bogus" end))
local changes=0
g:GetPropertyChangedSignal("StartCorner"):Connect(function(...) assert(select("#",...)==0); changes=changes+1 end)
g.StartCorner=Enum.StartCorner.BottomRight
g.StartCorner=Enum.StartCorner.BottomRight
g.HorizontalAlignment=Enum.HorizontalAlignment.Right
g:SetProperty("VerticalAlignment",Enum.VerticalAlignment.Bottom)
g.SortOrder=Enum.SortOrder.Name
assert(g.StartCorner=="BottomRight" and g.HorizontalAlignment=="Right" and g.VerticalAlignment=="Bottom" and g.SortOrder=="Name")
assert(g:GetProperty("StartCorner")=="BottomRight")
local clone=g:Clone()
assert(clone.StartCorner=="BottomRight" and clone.SortOrder=="Name")
task.wait(.05)
assert(changes==1)
print("LOCAL_GRID_PLACEMENT_OK")
"""};
project.Scripts.Add(script);
var logs=new List<string>();
var runtime=new LuaXRuntime(project,output:logs.Add);
runtime.Run(script.Id);
for(int i=0;i<15;i++)runtime.Update(.025f);
if(!logs.Contains("LOCAL_GRID_PLACEMENT_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LOCAL_GRID_PLACEMENT_OK");
var math=typeof(LuaXRuntime).Assembly.GetType("BullerStudio.Services.LocalGridPlacement")??throw new Exception("Missing grid placement calculation.");
var cell=math.GetMethod("Cell")??throw new Exception("Missing cell calculation.");
var dimensions=math.GetMethod("Dimensions")??throw new Exception("Missing grid dimensions.");
void Check(string fill,string corner,int index,int x,int y)
{
    if(cell.Invoke(null,[index,5,3,fill,corner]) is not ValueTuple<int,int> actual || actual!=(x,y))
        throw new Exception($"Grid cell mismatch: {fill} {corner} {index}.");
}
Check("Horizontal","TopLeft",0,0,0);Check("Horizontal","TopRight",0,2,0);
Check("Horizontal","BottomLeft",0,0,1);Check("Horizontal","BottomRight",0,2,1);
Check("Horizontal","BottomRight",4,1,0);
Check("Vertical","TopLeft",0,0,0);Check("Vertical","TopRight",0,1,0);
Check("Vertical","BottomLeft",0,0,2);Check("Vertical","BottomRight",0,1,2);
Check("Vertical","BottomRight",4,0,1);
if(dimensions.Invoke(null,[5,3,"Horizontal"]) is not ValueTuple<int,int> horizontal || horizontal!=(3,2)
    || dimensions.Invoke(null,[5,3,"Vertical"]) is not ValueTuple<int,int> vertical || vertical!=(2,3))
    throw new Exception("Grid dimensions mismatch.");
Console.WriteLine("LOCAL_GRID_CELL_MATH_OK");

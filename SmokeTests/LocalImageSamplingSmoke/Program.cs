using BullerStudio.Models;
using BullerStudio.Services;

var project=new GameProject();
var label=new SceneNode {Type="ImageLabel",Name="Label"};
var button=new SceneNode {Type="ImageButton",Name="Button"};
label.Children.Add(new SceneNode {Type="Folder",Name="ResampleMode"});
project.Gui.Children[0].Children.AddRange([label,button]);
var script=new GameScript {Source="""
local g=game.StarterGui.ScreenGui
local l,b=g.Label,g.Button
assert(l.ResampleMode=="Default" and l.TileSize==UDim2.fromScale(1,1),"missing image sampling properties")
assert(b.ResampleMode=="Default" and b.TileSize==UDim2.fromScale(1,1))
assert(l:FindFirstChild("ResampleMode")~=nil)
local samples,tiles=0,0
l:GetPropertyChangedSignal("ResampleMode"):Connect(function(...) assert(select("#",...)==0); samples=samples+1 end)
l:GetPropertyChangedSignal("TileSize"):Connect(function(...) assert(select("#",...)==0); tiles=tiles+1 end)
l.ResampleMode=Enum.ResamplerMode.Pixelated
l.ResampleMode=Enum.ResamplerMode.Pixelated
l:SetProperty("TileSize",UDim2.new(.5,10,.25,5))
l.TileSize=UDim2.new(.5,10,.25,5)
assert(l:GetProperty("ResampleMode")=="Pixelated" and l.TileSize==UDim2.new(.5,10,.25,5))
b:SetProperty("ResampleMode",Enum.ResamplerMode.Pixelated)
b.TileSize=UDim2.fromOffset(8,12)
assert(b.ResampleMode=="Pixelated" and b:GetProperty("TileSize")==UDim2.fromOffset(8,12))
assert(not pcall(function() l.ResampleMode="Bogus" end))
assert(not pcall(function() l.TileSize=Vector2.new(1,1) end))
local clone=l:Clone()
assert(clone.ResampleMode=="Pixelated" and clone.TileSize==l.TileSize)
task.wait(.05)
assert(samples==1 and tiles==1)
print("LOCAL_IMAGE_SAMPLING_OK")
"""};
project.Scripts.Add(script);
var logs=new List<string>();
var runtime=new LuaXRuntime(project,output:logs.Add);
runtime.Run(script.Id);
for(int i=0;i<15;i++)runtime.Update(.025f);
if(!logs.Contains("LOCAL_IMAGE_SAMPLING_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LOCAL_IMAGE_SAMPLING_OK");
var math=typeof(LuaXRuntime).Assembly.GetType("BullerStudio.Services.LocalImageSampling")??throw new Exception("Missing tile geometry.");
var resolve=math.GetMethod("ResolveTileSize")??throw new Exception("Missing tile resolver.");
void Check(float[]? scale,float[]? offset,double width,double height,double w,double h)
{
    if(resolve.Invoke(null,[scale,offset,width,height]) is not ValueTuple<double,double> result
        || Math.Abs(result.Item1-w)>.0001||Math.Abs(result.Item2-h)>.0001)throw new Exception("Tile geometry mismatch.");
}
Check([1,1],[0,0],100,80,100,80);
Check([.5f,.25f],[10,5],100,80,60,25);
Check([.5f,.25f],[10,5],200,160,110,45);
Check([0,0],[8,12],100,80,8,12);
Check([0,0],[0,-5],100,80,1,1);
Check(null,null,100,80,100,80);
Check([100,100],[0,0],100000,100000,1000000,1000000);
Console.WriteLine("LOCAL_IMAGE_TILE_GEOMETRY_OK");

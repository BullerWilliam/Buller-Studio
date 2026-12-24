using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
Run(scene,"""
    local t=workspace.Terrain
    local function fill(x,y,z,material) t:FillBlock(Vector3.new(x*4,y*4,z*4),Vector3.new(4,4,4),material) end
    fill(-2,1,-1,Enum.Material.Grass)
    fill(-1,1,0,Enum.Material.Rock)
    fill(0,1,-1,Enum.Material.Sand)
    fill(5,2,6,Enum.Material.Slate)
    fill(5,2,7,Enum.Material.Sand)
    fill(6,2,6,Enum.Material.Slate)
    fill(6,2,7,Enum.Material.Sand)
    fill(15,2,16,Enum.Material.Sand)
    fill(15,2,17,Enum.Material.Sand)
    fill(16,2,16,Enum.Material.Sand)
    fill(16,2,17,Enum.Material.Sand)
    local bounds=Region3int16.new(Vector3int16.new(-2,1,-1),Vector3int16.new(0,2,1))
    local snapshot=t:CopyRegion(bounds); assert(snapshot and snapshot:IsA("TerrainRegion"),"copy snapshot")
    assert(snapshot.SizeInCells==Vector3.new(2,1,2) and snapshot.Parent==nil,"snapshot dimensions")
    assert(not pcall(function() snapshot.SizeInCells=Vector3.new(1,1,1) end))
    assert(t:CountCells()==11,"initial cell count")
    fill(-2,1,-1,Enum.Material.Sand)
    t:PasteRegion(snapshot,Vector3int16.new(5,2,6),false)
    assert(t:CountCells()==11,"preserve existing empties")
    t:PasteRegion(snapshot,Vector3int16.new(15,2,16),true)
    assert(t:CountCells()==9,"overwrite empty cells")
    local clone=snapshot:Clone(); assert(clone and clone.SizeInCells==snapshot.SizeInCells); clone.Name="Snapshot";clone:SetProperty("Parent",game.ServerStorage)
    snapshot:Destroy()
    assert(not pcall(function() t:PasteRegion(snapshot,Vector3int16.new(0,0,0),true) end))
    assert(not pcall(function() t:CopyRegion(Region3int16.new(Vector3int16.new(0,0,0),Vector3int16.new(100,100,100))) end))
    assert(not pcall(function() t:CopyRegion(Region3int16.new(Vector3int16.new(2,0,0),Vector3int16.new(1,1,1))) end))
    assert(not pcall(function() t:PasteRegion(clone,Vector3int16.new(32767,0,0),true) end))
    assert(not pcall(function() t:PasteRegion(clone,Vector3.new(),true) end) and t:CountCells()==9)
    print("LOCAL_TERRAIN_REGION_COPY_PASTE_OK")
    ""","LOCAL_TERRAIN_REGION_COPY_PASTE_OK");
var terrain=scene.Workspace.Children.Single(n=>n.Type=="Terrain");
var expected=new Dictionary<string,string>{{"TerrainCell_-2_1_-1","Sand"},{"TerrainCell_-1_1_0","Rock"},{"TerrainCell_0_1_-1","Sand"},
    {"TerrainCell_5_2_6","Grass"},{"TerrainCell_5_2_7","Sand"},{"TerrainCell_6_2_6","Slate"},{"TerrainCell_6_2_7","Rock"},
    {"TerrainCell_15_2_16","Grass"},{"TerrainCell_16_2_17","Rock"}};
if(terrain.Children.Count!=expected.Count||terrain.Children.Any(n=>expected.GetValueOrDefault(n.Name)!=n.Material||!n.Anchored||!n.CanCollide||n.Size.Any(s=>s!=4)))
    throw new Exception("Exact terrain cell contents after merge/overwrite.");
var saved=scene.ServerStorage.Children.Single(n=>n.Type=="TerrainRegion");
if(saved.LocalTerrainRegion?.Materials.Count!=2||saved.LocalTerrainRegion.Materials[0]!="Grass"||saved.LocalTerrainRegion.Materials[3]!="Rock")throw new Exception("Snapshot immutability.");
var restored=JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(scene,GameProjectStore.JsonOptions),GameProjectStore.JsonOptions)!;GameProjectStore.EnsureProject(restored);
Run(restored,"""
    local t=workspace.Terrain; local snapshot=game.ServerStorage.Snapshot
    assert(snapshot and snapshot.SizeInCells==Vector3.new(2,1,2) and snapshot.IsSmooth==false)
    t:Clear(); assert(t:CountCells()==0)
    t:PasteRegion(snapshot,Vector3int16.new(-10,-2,-3),true)
    assert(t:CountCells()==2)
    local empty=Instance.new("TerrainRegion"); assert(empty.SizeInCells==Vector3.zero)
    assert(not pcall(function() t:PasteRegion(empty,Vector3int16.new(),true) end))
    empty:Destroy()
    print("LOCAL_TERRAIN_REGION_RELOAD_OK")
    ""","LOCAL_TERRAIN_REGION_RELOAD_OK");
var cells=restored.Workspace.Children.Single(n=>n.Type=="Terrain").Children;
if(cells.Count!=2||!cells.Any(n=>n.Name=="TerrainCell_-10_-2_-3"&&n.Material=="Grass"&&n.Position.SequenceEqual([-40f,-8,-12]))||
    !cells.Any(n=>n.Name=="TerrainCell_-9_-2_-2"&&n.Material=="Rock"&&n.Position.SequenceEqual([-36f,-8,-8])))throw new Exception("Reload/paste exact negative coordinates.");
var quota=new GameProject();
Run(quota,"""
    local t=workspace.Terrain; local bounds=Region3int16.new(Vector3int16.new(-16,0,0),Vector3int16.new(0,16,16)); local snapshots={}
    for i=1,16 do snapshots[i]=t:CopyRegion(bounds) end
    assert(not pcall(function() t:CopyRegion(bounds) end))
    assert(not pcall(function() snapshots[1]:Clone() end))
    snapshots[1]:Destroy()
    local replacement=t:CopyRegion(bounds); assert(replacement.SizeInCells==Vector3.new(16,16,16))
    print("LOCAL_TERRAIN_REGION_QUOTA_OK")
    ""","LOCAL_TERRAIN_REGION_QUOTA_OK");
var capacity=new GameProject();
var one=new SceneNode{Type="TerrainRegion",Name="One",LocalTerrainRegion=new LocalTerrainRegionData{X=1,Y=1,Z=1,Materials=new(){{0,"Grass"}}}};
capacity.ServerStorage.Children.Add(one);
var capScript=new GameScript{Name="Capacity",Source="""
    local t=workspace.Terrain; local region=game.ServerStorage.One
    assert(t:CountCells()==4096)
    assert(not pcall(function() t:PasteRegion(region,Vector3int16.new(10,10,10),true) end),"capacity")
    assert(t:CountCells()==4096)
    print("LOCAL_TERRAIN_REGION_ATOMIC_LIMIT_OK")
    """};
capacity.Scripts.Add(capScript);var capLog=new List<string>();var capRuntime=new LuaXRuntime(capacity,output:capLog.Add);
var capTerrain=capacity.Workspace.Children.Single(n=>n.Type=="Terrain");
for(int x=0;x<4096;x++)capTerrain.Children.Add(new SceneNode{Type="Part",Name=LocalTerrainRegionData.CellName(x,0,0),Material="Rock",Position=[x*4,0,0],Size=[4,4,4],Anchored=true,IsExplorerVisible=false});
capRuntime.Run(capScript.Id);
if(!capLog.SequenceEqual(["LOCAL_TERRAIN_REGION_ATOMIC_LIMIT_OK","Capacity finished."])||capTerrain.Children.Count!=4096||capTerrain.Children.Any(n=>n.Material!="Rock"))
    throw new Exception("Atomic cell budget check: "+string.Join(Environment.NewLine,capLog));
Console.WriteLine("LOCAL_TERRAIN_REGION_ATOMIC_LIMIT_OK");
static void Run(GameProject scene,string source,string sentinel)
{
    scene.Scripts.Clear();var script=new GameScript{Source=source};scene.Scripts.Add(script);var logs=new List<string>();
    new LuaXRuntime(scene,output:logs.Add).Run(script.Id);
    if(!logs.SequenceEqual([sentinel,$"{script.Name} finished."]))throw new Exception(string.Join(Environment.NewLine,logs));
    Console.WriteLine(sentinel);
}

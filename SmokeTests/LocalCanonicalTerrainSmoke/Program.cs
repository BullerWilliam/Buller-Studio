using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
Run(scene,"""
    local t=workspace.Terrain
    local f=CFrame.new(0,0,0)*CFrame.Angles(0,0,math.pi/2)
    t:FillBlock(f,Vector3.new(12,4,4),Enum.Material.Grass)
    assert(t:CountCells()==3,"canonical rotated block")
    t:FillBlock(CFrame.new(0,4,0),Vector3.new(4,4,4),Enum.Material.Sand)
    t:FillBlock(CFrame.new(0,-4,0),Vector3.new(4,4,4),Enum.Material.Air)
    assert(t:CountCells()==2,"canonical air erase")
    t:FillRegion(Region3.new(Vector3.new(-8,0,8),Vector3.new(0,4,16)),4,Enum.Material.Rock)
    assert(t:CountCells()==6,"aligned region")
    local count=t:CountCells()
    assert(not pcall(function() t:FillRegion(Region3.new(Vector3.zero,Vector3.new(5,4,4)),4,Enum.Material.Sand) end))
    assert(not pcall(function() t:FillRegion(Region3.new(Vector3.zero,Vector3.new(4,4,4)),8,Enum.Material.Sand) end))
    assert(not pcall(function() t:FillBlock(CFrame.new(),Vector3.new(1024,1024,1024),Enum.Material.Sand) end))
    assert(not pcall(function() t:FillBlock(CFrame.new(),Vector3.new(-1,4,4),Enum.Material.Sand) end))
    assert(t:CountCells()==count,"invalid operations atomic")
    t:FillCylinder(CFrame.new(40,0,0),12,2,Enum.Material.Slate)
    assert(t:CountCells()==9,"canonical cylinder")
    t:FillWedge(CFrame.new(80,0,0),Vector3.new(12,12,4),Enum.Material.Sand)
    assert(t:CountCells()==15,"canonical wedge")
    t:FillBlock(Vector3.new(100,0,0),Vector3.new(4,4,4),Enum.Material.Grass)
    assert(t:CountCells()==16,"legacy overload")
    print("LOCAL_CANONICAL_TERRAIN_OK")
    ""","LOCAL_CANONICAL_TERRAIN_OK");
var terrain=scene.Workspace.Children.Single(n=>n.Type=="Terrain");
var expected=new Dictionary<string,string>{{"TerrainCell_0_0_0","Grass"},{"TerrainCell_0_1_0","Sand"},
    {"TerrainCell_-2_0_2","Rock"},{"TerrainCell_-2_0_3","Rock"},{"TerrainCell_-1_0_2","Rock"},{"TerrainCell_-1_0_3","Rock"},
    {"TerrainCell_10_-1_0","Slate"},{"TerrainCell_10_0_0","Slate"},{"TerrainCell_10_1_0","Slate"},
    {"TerrainCell_19_-1_0","Sand"},{"TerrainCell_19_0_0","Sand"},{"TerrainCell_19_1_0","Sand"},
    {"TerrainCell_20_-1_0","Sand"},{"TerrainCell_20_0_0","Sand"},{"TerrainCell_21_-1_0","Sand"},
    {"TerrainCell_25_0_0","Grass"}};
if(terrain.Children.Count!=expected.Count||terrain.Children.Any(n=>expected.GetValueOrDefault(n.Name)!=n.Material||!n.Anchored||n.Size.Any(s=>s!=4)))throw new Exception("Exact cells");
var restored=JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(scene,GameProjectStore.JsonOptions),GameProjectStore.JsonOptions)!;GameProjectStore.EnsureProject(restored);
Run(restored,"""
    local t=workspace.Terrain;assert(t:CountCells()==16)
    t:FillRegion(Region3.new(Vector3.new(-8,0,8),Vector3.new(0,4,16)),4,Enum.Material.Air)
    assert(t:CountCells()==12)
    print("LOCAL_CANONICAL_TERRAIN_RELOAD_OK")
    ""","LOCAL_CANONICAL_TERRAIN_RELOAD_OK");
var rotated=new GameProject();
Run(rotated,"""
    local t=workspace.Terrain
    local f=CFrame.new(12,-8,20)*CFrame.Angles(0,0,math.pi/2)
    t:FillCylinder(f,12,2,Enum.Material.Slate)
    assert(t:CountCells()==3)
    t:FillCylinder(f,12,2,Enum.Material.Air)
    assert(t:CountCells()==0)
    local mixed=CFrame.new(0,0,0)*CFrame.Angles(math.rad(31),math.rad(22),math.rad(19))
    t:FillBlock(mixed,Vector3.new(12,12,12),Enum.Material.Grass)
    assert(t:CountCells()>1)
    t:FillBlock(mixed,Vector3.new(12,12,12),Enum.Material.Air)
    assert(t:CountCells()==0)
    print("LOCAL_CANONICAL_TERRAIN_ROTATION_ERASE_OK")
    ""","LOCAL_CANONICAL_TERRAIN_ROTATION_ERASE_OK");
var capacity=new GameProject();
GameProjectStore.EnsureProject(capacity);
var capTerrain=capacity.Workspace.Children.Single(n=>n.Type=="Terrain");
for(int x=0;x<4096;x++)capTerrain.Children.Add(new SceneNode{Type="Part",Name=LocalTerrainRegionData.CellName(x,0,0),Material="Rock",Position=[x*4,0,0],Size=[4,4,4],Anchored=true,IsExplorerVisible=false});
Run(capacity,"""
    local t=workspace.Terrain;assert(t:CountCells()==4096)
    assert(not pcall(function() t:FillBlock(CFrame.new(0,4,0),Vector3.new(4,12,4),Enum.Material.Sand) end))
    assert(t:CountCells()==4096)
    print("LOCAL_CANONICAL_TERRAIN_CAPACITY_OK")
    ""","LOCAL_CANONICAL_TERRAIN_CAPACITY_OK");
if(capTerrain.Children.Count!=4096||capTerrain.Children.Any(n=>n.Material!="Rock"))throw new Exception("Capacity must not recolor existing cells.");
static void Run(GameProject scene,string source,string sentinel)
{
    scene.Scripts.Clear();var script=new GameScript{Source=source};scene.Scripts.Add(script);var logs=new List<string>();
    new LuaXRuntime(scene,output:logs.Add).Run(script.Id);
    if(!logs.SequenceEqual([sentinel,$"{script.Name} finished."]))throw new Exception(string.Join(Environment.NewLine,logs));
    Console.WriteLine(sentinel);
}

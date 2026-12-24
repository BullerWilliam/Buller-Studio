using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
var lua=new GameScript{Source="""
local t=workspace.Terrain
assert(type(t.ReadVoxels)=="function" and type(t.WriteVoxels)=="function" and type(t.ReplaceMaterial)=="function","voxel API missing")
local function region(a,b) return Region3.new(Vector3.new(table.unpack(a)),Vector3.new(table.unpack(b))) end
local r=region({-8,-4,4},{0,8,12})
local materials,occupancy=t:ReadVoxels(r,4)
assert(materials.Size==Vector3.new(2,3,2) and occupancy.Size==Vector3.new(2,3,2))
for x=1,2 do for y=1,3 do for z=1,2 do
    assert(materials[x][y][z]==Enum.Material.Air and occupancy[x][y][z]==0)
end end end
materials[1][1][2]=Enum.Material.Grass; occupancy[1][1][2]=1
materials[2][3][1]=Enum.Material.Water; occupancy[2][3][1]=1
materials[2][2][2]=Enum.Material.Rock; occupancy[2][2][2]=1
materials[1][2][1]=Enum.Material.Sand
local outside=region({8,8,8},{12,12,12}); t:FillRegion(outside,4,Enum.Material.Sand)
t:WriteVoxels(r,4,materials,occupancy)
assert(t:CountCells()==4)
local function verify()
    local m,o=t:ReadVoxels(r,4)
    assert(m[1][1][2]==Enum.Material.Grass and o[1][1][2]==1)
    assert(m[2][3][1]==Enum.Material.Water and o[2][3][1]==1)
    assert(m[2][2][2]==Enum.Material.Rock and o[2][2][2]==1)
    assert(m[1][2][1]==Enum.Material.Air and o[1][2][1]==0)
    return m,o
end
materials[1][1][2]=Enum.Material.Mud; occupancy[1][1][2]=0
local m,o=verify(); m[1][1][2]=Enum.Material.Mud; o[1][1][2]=0; verify()
local function bad(fn) assert(not pcall(fn),"expected voxel validation error") end
m,o=verify();o[2][3][1]=.5;bad(function() t:WriteVoxels(r,4,m,o) end);verify()
m,o=verify();m[2][3][1]="Fake";bad(function() t:WriteVoxels(r,4,m,o) end);verify()
m,o=verify();m[2][3][1]=Enum.Material.Air;bad(function() t:WriteVoxels(r,4,m,o) end);verify()
m,o=verify();m[1][1][2]=nil;bad(function() t:WriteVoxels(r,4,m,o) end);verify()
m,o=verify();m[1][1][3]=Enum.Material.Wood;bad(function() t:WriteVoxels(r,4,m,o) end);verify()
m,o=verify();m[1][1].Extra=1;bad(function() t:WriteVoxels(r,4,m,o) end);verify()
m,o=verify();m.Size=Vector3.new(2,2,2);bad(function() t:WriteVoxels(r,4,m,o) end);verify()
bad(function() t:ReadVoxels(r,2) end)
bad(function() t:ReadVoxels(region({1,0,0},{5,4,4}),4) end)
bad(function() t:ReadVoxels(region({0,0,0},{0,4,4}),4) end)
bad(function() t:ReadVoxels(region({0,0,0},{128,128,128}),4) end)
t:ReplaceMaterial(r,4,Enum.Material.Grass,Enum.Material.Sand)
m,o=t:ReadVoxels(r,4); assert(m[1][1][2]==Enum.Material.Sand and m[2][3][1]==Enum.Material.Water)
t:ReplaceMaterial(r,4,Enum.Material.Rock,Enum.Material.Air)
m,o=t:ReadVoxels(r,4); assert(m[2][2][2]==Enum.Material.Air and o[2][2][2]==0 and t:CountCells()==3)
t:ReplaceMaterial(r,4,Enum.Material.Air,Enum.Material.Grass)
m,o=t:ReadVoxels(r,4);assert(m[2][2][2]==Enum.Material.Grass and o[2][2][2]==1 and t:CountCells()==13)
local a,b=t:ReadVoxels(outside,4);assert(a[1][1][1]==Enum.Material.Sand and b[1][1][1]==1)
local snap=t:CopyRegion(Region3int16.new(Vector3int16.new(-2,-1,1),Vector3int16.new(0,2,3)))
t:PasteRegion(snap,Vector3int16.new(20,0,0),true)
local copied=region({80,0,0},{88,12,8});a,b=t:ReadVoxels(copied,4)
assert(a[2][3][1]==Enum.Material.Water and a[1][1][2]==Enum.Material.Sand and t:CountCells()==25)
print("LOCAL_TERRAIN_VOXELS_OK")
"""};
scene.Scripts.Add(lua);var logs=new List<string>();new LuaXRuntime(scene,output:logs.Add).Run(lua.Id);
if(!logs.Contains("LOCAL_TERRAIN_VOXELS_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
var terrain=GameProjectStore.Flatten(scene.Workspace.Children).Single(n=>n.Type=="Terrain");
if(terrain.Children.Count!=25||terrain.Children.Count(n=>n.Material=="Water"&&!n.CanCollide&&!n.CanTouch)!=2)throw new Exception("Actual sparse cells differ.");
var restored=JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(scene,GameProjectStore.JsonOptions),GameProjectStore.JsonOptions)!;GameProjectStore.EnsureProject(restored);
var reload=new GameScript{Source="""
local t=workspace.Terrain
local r=Region3.new(Vector3.new(-8,-4,4),Vector3.new(0,8,12))
local m,o=t:ReadVoxels(r,4)
assert(m[2][3][1]==Enum.Material.Water and o[2][3][1]==1 and m[1][1][2]==Enum.Material.Sand and t:CountCells()==25)
print("LOCAL_TERRAIN_VOXELS_RELOAD_OK")
t:Clear();local full=Region3.new(Vector3.new(0,0,0),Vector3.new(64,64,64));t:FillRegion(full,4,Enum.Material.Grass)
assert(t:CountCells()==4096)
local extra=Region3.new(Vector3.new(60,0,0),Vector3.new(68,4,4));local a,b=t:ReadVoxels(extra,4)
a[1][1][1]=Enum.Material.Sand;a[2][1][1]=Enum.Material.Water;b[2][1][1]=1
assert(not pcall(function() t:WriteVoxels(extra,4,a,b) end))
assert(not pcall(function() t:ReplaceMaterial(extra,4,Enum.Material.Air,Enum.Material.Water) end))
a,b=t:ReadVoxels(extra,4);assert(t:CountCells()==4096 and a[1][1][1]==Enum.Material.Grass and a[2][1][1]==Enum.Material.Air)
a[1][1][1]=Enum.Material.Air;b[1][1][1]=0;a[2][1][1]=Enum.Material.Water;b[2][1][1]=1
t:WriteVoxels(extra,4,a,b);a,b=t:ReadVoxels(extra,4);assert(t:CountCells()==4096 and a[1][1][1]==Enum.Material.Air and a[2][1][1]==Enum.Material.Water)
print("LOCAL_TERRAIN_VOXELS_CAPACITY_OK")
"""};
restored.Scripts.Clear();restored.Scripts.Add(reload);logs.Clear();new LuaXRuntime(restored,output:logs.Add).Run(reload.Id);
foreach(var marker in new[]{"LOCAL_TERRAIN_VOXELS_RELOAD_OK","LOCAL_TERRAIN_VOXELS_CAPACITY_OK"})if(!logs.Contains(marker))throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LOCAL_TERRAIN_VOXELS_OK");foreach(var marker in logs.Where(l=>l.StartsWith("LOCAL_TERRAIN_VOXELS_")))Console.WriteLine(marker);

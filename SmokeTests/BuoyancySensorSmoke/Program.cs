using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
var lua=new GameScript {Source="""
local terrain=workspace.Terrain
local detached=Instance.new("BuoyancySensor")
assert(detached:IsA("BuoyancySensor") and detached:IsA("SensorBase") and detached:IsA("Instance"),"line 9")
assert(detached.TouchingSurface==false and detached.FullySubmerged==false,"line 10")
local p=Instance.new("Part",workspace);p.Name="BuoyancyPart";p.Anchored=true;p.Size=Vector3.new(8,4,4);p.Position=Vector3.new(-2,0,0)
local s=Instance.new("BuoyancySensor",p);s.Name="Buoyancy"
assert(s.Parent==p and s.UpdateType==Enum.SensorUpdateType.OnRead,"line 13")
local changes=0
s.OnSensorOutputChanged:Connect(function(...) assert(select("#",...)==0);changes=changes+1 end)
terrain:FillBlock(CFrame.new(0,0,0),Vector3.new(4,4,4),Enum.Material.Water)
assert(s.TouchingSurface and not s.FullySubmerged,"line 17")
terrain:FillBlock(CFrame.new(-4,0,0),Vector3.new(4,4,4),Enum.Material.Water)
terrain:FillBlock(CFrame.new(-2,4,0),Vector3.new(8,4,4),Enum.Material.Water)
assert(s.TouchingSurface and s.FullySubmerged,"line 20")
terrain:FillBlock(CFrame.new(-2,4,0),Vector3.new(8,4,4),Enum.Material.Air)
assert(s.TouchingSurface and not s.FullySubmerged,"line 22")
assert(changes==3,"exact output transitions")
s.UpdateType=Enum.SensorUpdateType.Manual
s.TouchingSurface=false;s.FullySubmerged=true
local saved=changes
terrain:Clear()
s:Sense()
assert(not s.TouchingSurface and s.FullySubmerged and changes==saved,"line 29")
s.TouchingSurface=true;s.TouchingSurface=true
assert(changes==saved+1,"line 31")
assert(s:GetProperty("FullySubmerged")==true,"line 32")
s:SetProperty("TouchingSurface",false)
assert(not s.TouchingSurface,"line 34")
local clone=p:Clone();assert(clone.Buoyancy.UpdateType==Enum.SensorUpdateType.Manual and clone.Buoyancy.FullySubmerged)
assert(not pcall(function() s.UpdateType="Invalid" end),"line 36")
print("BUOYANCY_SENSOR_OK")
"""};
scene.Scripts.Add(lua);
var logs=new List<string>();new LuaXRuntime(scene,output:logs.Add).Run(lua.Id);
if(!logs.Contains("BUOYANCY_SENSOR_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
var saved=JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(scene,GameProjectStore.JsonOptions),GameProjectStore.JsonOptions)!;GameProjectStore.EnsureProject(saved);
saved.Scripts.Clear();var check=new GameScript{Source="""
local s=workspace.BuoyancyPart.Buoyancy
assert(s.UpdateType==Enum.SensorUpdateType.Manual and s.FullySubmerged and not s.TouchingSurface,"line 45")
s.UpdateType=Enum.SensorUpdateType.OnRead
assert(not s.TouchingSurface and not s.FullySubmerged,"line 47")
print("BUOYANCY_SENSOR_RELOAD_OK")
"""};
saved.Scripts.Add(check);var logs2=new List<string>();new LuaXRuntime(saved,output:logs2.Add).Run(check.Id);
if(!logs2.Contains("BUOYANCY_SENSOR_RELOAD_OK"))throw new Exception(string.Join(Environment.NewLine,logs2));
Console.WriteLine("BUOYANCY_SENSOR_OK");

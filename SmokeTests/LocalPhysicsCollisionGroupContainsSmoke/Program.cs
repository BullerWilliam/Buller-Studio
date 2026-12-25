using BullerStudio.Models;
using BullerStudio.Services;
var scene=new GameProject();
var script=new GameScript { Source="""
local physics=game:GetService("PhysicsService")
local function mark(x) workspace:SetAttribute("m",x) end
physics:RegisterCollisionGroup("Ghost"); mark("registered")
local p=Instance.new("Part",workspace);p.Name="Target";physics:SetPartCollisionGroup(p,"Ghost"); mark("set")
assert(physics:CollisionGroupContainsPart("Ghost",p)==true); mark("first")
assert(physics:CollisionGroupContainsPart("Default",p)==false); mark("second")
p.CollisionGroup="Default"; assert(physics:CollisionGroupContainsPart("Ghost",p)==false); mark("direct")
p.CollisionGroup="Ghost"; physics:RenameCollisionGroup("Ghost","Specter"); mark("rename")
assert(physics:CollisionGroupContainsPart("Specter",p)==true); mark("specter")
local changes=0
p:GetPropertyChangedSignal("CollisionGroup"):Connect(function() changes=changes+1 end)
physics:SetPartCollisionGroup(p,"Specter"); assert(changes==0,"identical assignment signalled")
physics:SetPartCollisionGroup(p,"Default"); assert(changes==1 and p.CollisionGroup=="Default","explicit assignment signal")
p.CollisionGroup="Specter"
assert(physics:CollisionGroupContainsPart("Ghost",p)==false); mark("old")
assert(physics:CollisionGroupContainsPart("Unknown",p)==false); mark("unknown")
assert(not pcall(function() physics:CollisionGroupContainsPart("Specter",workspace) end)); mark("wrong")
physics:UnregisterCollisionGroup("Specter"); mark("unregister")
assert(physics:CollisionGroupContainsPart("Default",p)==true); mark("default")
p:Destroy(); assert(not pcall(function() physics:CollisionGroupContainsPart("Default",p) end)); mark("stale")
workspace:SetAttribute("PhysicsSmokeMarker","ok")
print("LOCAL_PHYSICS_COLLISION_GROUP_CONTAINS_OK")
"""};
scene.Scripts.Add(script);
var logs=new List<string>(); new LuaXRuntime(scene,output:logs.Add).Run(script.Id);
var marker=scene.Workspace.Attributes.GetValueOrDefault("PhysicsSmokeMarker");
if(marker is null || marker.StringValue!="ok") throw new Exception("Lua success marker missing: "+scene.Workspace.Attributes.GetValueOrDefault("m")?.StringValue+" logs="+string.Join(" | ",logs));
if(logs.Any(x=>x.Contains("error",StringComparison.OrdinalIgnoreCase)||x.Contains("assertion failed",StringComparison.OrdinalIgnoreCase))) throw new Exception("Lua script errors: "+string.Join(" | ",logs));
if(!logs.Any(x=>x.Contains("LOCAL_PHYSICS_COLLISION_GROUP_CONTAINS_OK",StringComparison.Ordinal))) throw new Exception("Lua success log missing: "+string.Join(" | ",logs));
Console.WriteLine("LOCAL_PHYSICS_COLLISION_GROUP_CONTAINS_OK");

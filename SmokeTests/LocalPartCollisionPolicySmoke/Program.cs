using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();scene.Workspace.Gravity=50;
var lua=new GameScript{Source="""
local function p(n,x,y,size,anchored)
    local a=Instance.new("Part",workspace);a.Name=n;a.Size=size;a.Position=Vector3.new(x,y,0);a.Anchored=anchored;return a
end
local a=p("DropThrough",0,5,Vector3.new(2,2,2),false)
local b=p("FloorThrough",0,0,Vector3.new(8,2,8),true)
local c=p("DropStop",20,5,Vector3.new(2,2,2),false)
local d=p("FloorStop",20,0,Vector3.new(8,2,8),true)
assert(type(a.GetNoCollisionConstraints)=="function" and type(a.CanCollideWith)=="function","collision policy API missing")
assert(a:CanCollideWith(b) and b:CanCollideWith(a) and not a:CanCollideWith(a))
assert(#a:GetNoCollisionConstraints()==0)
local nc=Instance.new("NoCollisionConstraint",a);nc.Name="PassThrough";nc.Part0=a;nc.Part1=b
local function active()
    local list=a:GetNoCollisionConstraints();assert(#list==1 and list[1]==nc)
    assert(#b:GetNoCollisionConstraints()==1 and b:GetNoCollisionConstraints()[1]==nc)
    assert(not a:CanCollideWith(b) and not b:CanCollideWith(a) and a:CanCollideWith(c))
    return list
end
local copy=active();copy[1]=nil;active()
nc.Enabled=false;assert(a:CanCollideWith(b) and #a:GetNoCollisionConstraints()==0)
nc.Enabled=true;active()
nc.Part1=d;assert(a:CanCollideWith(b) and not a:CanCollideWith(d) and #b:GetNoCollisionConstraints()==0)
nc.Part1=b;active()
nc.Parent=nil;assert(a:CanCollideWith(b) and #a:GetNoCollisionConstraints()==0)
nc.Parent=a;active()
local duplicate=Instance.new("NoCollisionConstraint",a);duplicate.Part0=a;duplicate.Part1=b
assert(#a:GetNoCollisionConstraints()==2);duplicate:Destroy();active()
local invalid=Instance.new("NoCollisionConstraint",a);invalid.Part0=a;invalid.Part1=a;active();invalid:Destroy()
local foreign=Instance.new("Part",game:GetService("ServerStorage"));foreign.Name="Foreign"
nc.Part1=foreign;assert(#a:GetNoCollisionConstraints()==0 and #foreign:GetNoCollisionConstraints()==0 and not a:CanCollideWith(foreign));nc.Part1=b;active()
local ph=game:GetService("PhysicsService");ph:RegisterCollisionGroup("Ghost");ph:CollisionGroupSetCollidable("Ghost","Default",false)
c.CollisionGroup="Ghost";assert(not c:CanCollideWith(d) and not d:CanCollideWith(c))
ph:CollisionGroupSetCollidable("Ghost","Default",true);assert(c:CanCollideWith(d));c.CanCollide=false;assert(not d:CanCollideWith(c));c.CanCollide=true;assert(d:CanCollideWith(c))
local e=p("JointA",40,0,Vector3.new(2,2,2),true);local f=p("JointB",40,4,Vector3.new(2,2,2),true)
local w=Instance.new("WeldConstraint",e);w.Part0=e;w.Part1=f
assert(not e:CanCollideWith(f));w.Enabled=false;assert(e:CanCollideWith(f));w:Destroy();e:Destroy();f:Destroy()
local named=Instance.new("Folder",a);named.Name="CanCollideWith";assert(type(a.CanCollideWith)=="function")
assert(not pcall(function() a:CanCollideWith(named) end)); assert(not pcall(function() a:GetNoCollisionConstraints(b) end))
foreign:Destroy();assert(not pcall(function() a:CanCollideWith(foreign) end));active()
assert(c:CanCollideWith(d) and not a:CanCollideWith(b))
print("LOCAL_PART_COLLISION_POLICY_OK")
"""};
scene.Scripts.Add(lua);var logs=new List<string>();new LuaXRuntime(scene,output:logs.Add).Run(lua.Id);
if(!logs.Contains("LOCAL_PART_COLLISION_POLICY_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
var saved=JsonSerializer.Serialize(scene,GameProjectStore.JsonOptions);var restored=JsonSerializer.Deserialize<GameProject>(saved,GameProjectStore.JsonOptions)!;GameProjectStore.EnsureProject(restored);
var reload=new GameScript{Source="""
local a,b,c,d=workspace.DropThrough,workspace.FloorThrough,workspace.DropStop,workspace.FloorStop
assert(#a:GetNoCollisionConstraints()==1 and a:GetNoCollisionConstraints()[1]==a.PassThrough)
assert(not a:CanCollideWith(b) and c:CanCollideWith(d))
print("LOCAL_PART_COLLISION_POLICY_RELOAD_OK")
"""};
restored.Scripts.Clear();restored.Scripts.Add(reload);logs.Clear();var runtime=new LuaXRuntime(restored,output:logs.Add);runtime.Run(reload.Id);
if(!logs.Contains("LOCAL_PART_COLLISION_POLICY_RELOAD_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
var physics=new PhysicsSimulationService(restored,_=>{});for(int i=0;i<50;i++)physics.Step(.02f);
var aNode=restored.Workspace.Children.Single(n=>n.Name=="DropThrough");var cNode=restored.Workspace.Children.Single(n=>n.Name=="DropStop");
if(aNode.Position[1]>=-3||Math.Abs(cNode.Position[1]-2)>.05)throw new Exception($"Expected physical pass-through and stop; actual {aNode.Position[1]}, {cNode.Position[1]}");
Console.WriteLine("LOCAL_PART_COLLISION_POLICY_OK");Console.WriteLine("LOCAL_PART_COLLISION_POLICY_RELOAD_OK");Console.WriteLine("LOCAL_PART_COLLISION_POLICY_PHYSICS_OK");

using BullerStudio.Models;
using BullerStudio.Services;
using System.Text.Json;

var project=new GameProject();var test=new GameScript{Source="""
local function near(v,w) assert(typeof(v)=="Vector3" and (v-w).Magnitude<.001,tostring(v).." vs "..tostring(w)) end
local m=Instance.new("Model",workspace);m.Name="LiveBounds"
local b,s=m:GetBoundingBox();near(s,Vector3.zero)
local p=Instance.new("Part",m);p.Name="Primary";p.Anchored=true
p.Position=Vector3.new(10,20,30);p.Rotation=Vector3.new(0,90,0);p.Size=Vector3.new(2,4,6)
b,s=m:GetBoundingBox();near(b.Position,Vector3.new(10,20,30));near(s,Vector3.new(6,4,2))
near(m:GetExtentsSize(),s)
m.PrimaryPart=p
b,s=m:GetBoundingBox();near(b.RightVector,Vector3.new(0,0,-1));near(s,Vector3.new(2,4,6))
local sub=Instance.new("Model",m);sub.Name="Nested"
local q=Instance.new("Part",sub);q.Name="Secondary";q.Anchored=true;q.Position=Vector3.new(10,20,24);q.Rotation=Vector3.new(0,90,0);q.Size=Vector3.new(2,4,6)
near(m:GetExtentsSize(),Vector3.new(8,4,6))
b,s=m:GetBoundingBox();near(b.Position,Vector3.new(10,20,27));near(s,Vector3.new(8,4,6))
q.Size=Vector3.new(6,4,8);q.Position=Vector3.new(10,20,20)
near(m:GetExtentsSize(),Vector3.new(14,4,8))
b,s=m:GetBoundingBox();near(b.Position,Vector3.new(10,20,24));near(s,Vector3.new(14,4,8))
q.Parent=workspace
b,s=m:GetBoundingBox();near(s,Vector3.new(2,4,6));near(b.Position,p.Position)
q.Parent=sub
near(m:GetExtentsSize(),Vector3.new(14,4,8))
p.PivotOffset=CFrame.Angles(0,math.rad(90),0)
b,s=m:GetBoundingBox();near(b.RightVector,Vector3.new(-1,0,0));near(s,Vector3.new(8,4,14))
p.PivotOffset=CFrame.new(7,0,0)
b,s=m:GetBoundingBox();near(b.RightVector,Vector3.new(0,0,-1));near(s,Vector3.new(14,4,8))
m.PrimaryPart=nil
b,s=m:GetBoundingBox();near(s,Vector3.new(8,4,14));near(b.Position,Vector3.new(10,20,24))
m.PrimaryPart=p
local dec=Instance.new("Folder",m);dec.Name="GetExtentsSize";near(m:GetExtentsSize(),Vector3.new(14,4,8))
local clone=m:Clone();assert(clone.PrimaryPart==clone.Primary)
near(clone:GetExtentsSize(),Vector3.new(14,4,8));clone.Nested.Secondary.Parent=nil;near(clone:GetExtentsSize(),Vector3.new(2,4,6));near(m:GetExtentsSize(),Vector3.new(14,4,8));clone:Destroy()
assert(not pcall(function() clone:GetBoundingBox() end));assert(not pcall(function() clone:GetExtentsSize() end))
assert(not pcall(function() m:GetExtentsSize(1) end));assert(not pcall(function() m:GetBoundingBox({}) end))
print("LOCAL_LIVE_MODEL_BOUNDS_OK")
"""};project.Scripts.Add(test);var logs=new List<string>();new LuaXRuntime(project,output:logs.Add).Run(test.Id);
if(!logs.Contains("LOCAL_LIVE_MODEL_BOUNDS_OK"))throw new Exception(string.Join(Environment.NewLine,logs));Console.WriteLine("LOCAL_LIVE_MODEL_BOUNDS_OK");
var restored=JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(project,GameProjectStore.JsonOptions),GameProjectStore.JsonOptions)!;GameProjectStore.EnsureProject(restored);restored.Scripts.Clear();
var reload=new GameScript{Source="""
local m=workspace.LiveBounds;local p=m.Primary
assert(m.PrimaryPart==p and (m:GetExtentsSize()-Vector3.new(14,4,8)).Magnitude<.001)
local b,s=m:GetBoundingBox();assert((b.Position-Vector3.new(10,20,24)).Magnitude<.001)
m.Nested.Secondary:Destroy();assert((m:GetExtentsSize()-Vector3.new(2,4,6)).Magnitude<.001)
print("LOCAL_LIVE_MODEL_BOUNDS_RELOAD_OK")
"""};restored.Scripts.Add(reload);logs.Clear();new LuaXRuntime(restored,output:logs.Add).Run(reload.Id);
if(!logs.Contains("LOCAL_LIVE_MODEL_BOUNDS_RELOAD_OK"))throw new Exception(string.Join(Environment.NewLine,logs));Console.WriteLine("LOCAL_LIVE_MODEL_BOUNDS_RELOAD_OK");

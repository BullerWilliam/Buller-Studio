using BullerStudio.Models;
using BullerStudio.Services;
using System.Text.Json;

var project=new GameProject();var script=new GameScript{Source="""
local function near(v,w) assert(typeof(v)=="Vector3" and (v-w).Magnitude<.001,"vector "..tostring(v).." expected "..tostring(w)) end
local function frame(a,b)
    assert(typeof(a)=="CFrame","ExtentsCFrame missing")
    near(a.Position,b.Position);near(a.RightVector,b.RightVector);near(a.UpVector,b.UpVector);near(a.LookVector,b.LookVector)
end
local p=Instance.new("Part",workspace);p.Name="ExtentPart";p.Anchored=true;p.Size=Vector3.new(4,6,8);p.CFrame=CFrame.new(12,5,-4)*CFrame.Angles(.2,.6,-.4)
assert(typeof(p.ExtentsSize)=="Vector3","ExtentsSize missing")
near(p.ExtentsSize,p.Size);frame(p.ExtentsCFrame,p.CFrame)
local mesh=Instance.new("SpecialMesh",p);mesh.Scale=Vector3.new(10,12,8);mesh.Offset=Vector3.new(30,40,50)
p.PivotOffset=CFrame.new(4,6,3)*CFrame.Angles(.7,-.3,.4)
assert((p:GetPivot().Position-p.ExtentsCFrame.Position).Magnitude>1)
near(p.ExtentsSize,p.Size);frame(p.ExtentsCFrame,p.CFrame)
local function geometry()
    local body=p.ExtentsCFrame;local size=p.ExtentsSize
    local expected=body:PointToWorldSpace(Vector3.new(size.X/2,0,0))
    local start=expected+body.RightVector*10
    local hit=workspace:Raycast(start,-body.RightVector*20)
    assert(hit and hit.Instance==p,"physical ray misses extents")
    near(hit.Position,expected);near(hit.Normal,body.RightVector)
    near(p:GetClosestPointOnSurface(start),expected)
end
geometry()
p.Position=Vector3.new(-5,9,13);p.Rotation=Vector3.new(35,-25,19);p.Size=Vector3.new(7,3,5)
near(p:GetProperty("ExtentsSize"),Vector3.new(7,3,5));frame(p:GetProperty("ExtentsCFrame"),p.CFrame);geometry()
assert(p:Resize(Enum.NormalId.Right,2))
near(p.ExtentsSize,Vector3.new(9,3,5));frame(p.ExtentsCFrame,p.CFrame);geometry()
assert(not pcall(function() p.ExtentsSize=Vector3.new(1,1,1) end))
assert(not pcall(function() p.ExtentsCFrame=CFrame.new() end))
assert(not pcall(function() p:SetProperty("ExtentsSize",Vector3.zero) end))
assert(not pcall(function() p:SetProperty("ExtentsCFrame",CFrame.new()) end))
local folder=Instance.new("Folder",p);folder.Name="ExtentsSize";near(p.ExtentsSize,Vector3.new(9,3,5))
local other=Instance.new("Folder",p);other.Name="ExtentsCFrame";frame(p.ExtentsCFrame,p.CFrame)
local clone=p:Clone();near(clone.ExtentsSize,p.ExtentsSize);frame(clone.ExtentsCFrame,p.ExtentsCFrame)
clone.Size=Vector3.new(2,2,2);near(clone.ExtentsSize,Vector3.new(2,2,2));near(p.ExtentsSize,Vector3.new(9,3,5));clone:Destroy()
local q=Instance.new("Part",workspace);q.Name="Thin";q.Anchored=true;q.Position=Vector3.new(100,0,0);q.Size=Vector3.new(.02,3,5)
near(q.ExtentsSize,Vector3.new(.02,3,5));local hit=workspace:Raycast(Vector3.new(101,0,0),Vector3.new(-2,0,0))
assert(hit and hit.Instance==q);near(hit.Position,Vector3.new(100.01,0,0))
local wedge=Instance.new("WedgePart",workspace);wedge.Size=Vector3.new(6,4,8);wedge.CFrame=CFrame.new(200,20,30)*CFrame.Angles(.2,.3,.4)
near(wedge.ExtentsSize,wedge.Size);frame(wedge.ExtentsCFrame,wedge.CFrame)
local mp=Instance.new("MeshPart",workspace);mp.Size=Vector3.new(4,7,9);mp.Position=Vector3.new(250,20,10)
near(mp.ExtentsSize,mp.Size);frame(mp.ExtentsCFrame,mp.CFrame)
print("LOCAL_PART_EXTENTS_OK")
"""};project.Scripts.Add(script);var logs=new List<string>();new LuaXRuntime(project,output:logs.Add).Run(script.Id);
if(!logs.Contains("LOCAL_PART_EXTENTS_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LOCAL_PART_EXTENTS_OK");
var restored=JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(project,GameProjectStore.JsonOptions),GameProjectStore.JsonOptions)!;GameProjectStore.EnsureProject(restored);restored.Scripts.Clear();
var reload=new GameScript{Source="""
local p=workspace.ExtentPart
assert((p.ExtentsSize-Vector3.new(9,3,5)).Magnitude<.001)
assert((p.ExtentsCFrame.Position-p.CFrame.Position).Magnitude<.001)
assert((p.ExtentsCFrame.RightVector-p.CFrame.RightVector).Magnitude<.001)
assert((p:GetPivot().Position-p.ExtentsCFrame.Position).Magnitude>1)
print("LOCAL_PART_EXTENTS_RELOAD_OK")
"""};restored.Scripts.Add(reload);logs.Clear();new LuaXRuntime(restored,output:logs.Add).Run(reload.Id);
if(!logs.Contains("LOCAL_PART_EXTENTS_RELOAD_OK"))throw new Exception(string.Join(Environment.NewLine,logs));Console.WriteLine("LOCAL_PART_EXTENTS_RELOAD_OK");

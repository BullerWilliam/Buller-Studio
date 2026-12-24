using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
var lua=new GameScript{Source="""
local function v(x,y,z) return Vector3.new(x,y,z) end
local function near(a,b,label) assert(typeof(a)=="Vector3" and (a-b).Magnitude<.0005,label.." actual "..tostring(a).." expected "..tostring(b)) end
local p=Instance.new("Part",workspace);p.Name="QueryBox"
assert(type(p.GetClosestPointOnSurface)=="function","closest-point API missing")
p.Size=v(4,6,8);p.Position=v(0,0,0);p.Anchored=true
near(p:GetClosestPointOnSurface(v(9,2,6)),v(2,2,4),"box outer")
near(p:GetClosestPointOnSurface(v(-1,2,-3)),v(-1,2,-3),"box inner")
local f=CFrame.new(12,-7,4)*CFrame.Angles(.3,.4,-.7);p.CFrame=f
near(p:GetClosestPointOnSurface(f:PointToWorldSpace(v(9,-9,6))),f:PointToWorldSpace(v(2,-3,4)),"rotated box")
near(p:GetClosestPointOnSurface(f:PointToWorldSpace(v(1,2,3))),f:PointToWorldSpace(v(1,2,3)),"rotated box inner")
local s=Instance.new("Part",workspace);s.Name="QuerySphere";s.Shape="Ball";s.Size=v(6,6,6);s.Position=v(-10,5,20)
near(s:GetClosestPointOnSurface(v(-6,8,20)),v(-7.6,6.8,20),"sphere")
near(s:GetClosestPointOnSurface(s.Position),s.Position,"sphere center")
near(s:GetClosestPointOnSurface(s.Position+v(0,2,0)),s.Position+v(0,2,0),"sphere inner")
local e=Instance.new("Part",workspace);e.Shape="Ball";e.Size=v(8,4,2);e.CFrame=f
local q=v(2.4,1.6,0);local normal=v(.15,.4,0).Unit
near(e:GetClosestPointOnSurface(f:PointToWorldSpace(q+normal*3)),f:PointToWorldSpace(q),"ellipsoid true nearest")
near(e:GetClosestPointOnSurface(f:PointToWorldSpace(v(1,.5,.5))),f:PointToWorldSpace(v(1,.5,.5)),"ellipsoid inside")
local c=Instance.new("Part",workspace);c.Shape="Cylinder";c.Size=v(8,6,2);c.CFrame=f
local side=v(2.4,1,.8);local n=v(.15,0,.8).Unit
near(c:GetClosestPointOnSurface(f:PointToWorldSpace(side+n*3)),f:PointToWorldSpace(side),"elliptical cylinder side")
near(c:GetClosestPointOnSurface(f:PointToWorldSpace(v(1,8,.1))),f:PointToWorldSpace(v(1,3,.1)),"cap")
near(c:GetClosestPointOnSurface(f:PointToWorldSpace(side+n*3+v(0,8,0))),f:PointToWorldSpace(v(side.X,3,side.Z)),"rim")
near(c:GetClosestPointOnSurface(f:PointToWorldSpace(v(1,.5,.5))),f:PointToWorldSpace(v(1,.5,.5)),"cylinder inside")
local w=Instance.new("WedgePart",workspace);w.Name="QueryWedge";w.Size=v(4,4,4);w.CFrame=f
near(w:GetClosestPointOnSurface(f:PointToWorldSpace(v(0,2,-2))),f:PointToWorldSpace(v(0,0,0)),"wedge slope")
near(w:GetClosestPointOnSurface(f:PointToWorldSpace(v(0,-1,0))),f:PointToWorldSpace(v(0,-1,0)),"wedge inside")
local cw=Instance.new("CornerWedgePart",workspace);cw.Size=v(4,4,4);cw.CFrame=f
near(cw:GetClosestPointOnSurface(f:PointToWorldSpace(v(2,2,0))),f:PointToWorldSpace(v(0,0,0)),"corner wedge slope")
near(cw:GetClosestPointOnSurface(f:PointToWorldSpace(v(-1,-1,1))),f:PointToWorldSpace(v(-1,-1,1)),"corner wedge inside")
local mesh=Instance.new("MeshPart",workspace);mesh.Size=v(4,4,4);mesh.CFrame=f
near(mesh:GetClosestPointOnSurface(f:PointToWorldSpace(v(5,1,1))),f:PointToWorldSpace(v(2,1,1)),"mesh collision box")
local clone=p:Clone();near(clone:GetClosestPointOnSurface(f:PointToWorldSpace(v(5,0,0))),f:PointToWorldSpace(v(2,0,0)),"detached clone")
local named=Instance.new("Folder",p);named.Name="GetClosestPointOnSurface";assert(type(p.GetClosestPointOnSurface)=="function")
assert(not pcall(function() p:GetClosestPointOnSurface({X=1,Y=2,Z=3}) end))
assert(not pcall(function() p:GetClosestPointOnSurface(v(1,2,3),v(4,5,6)) end))
assert(not pcall(function() p:GetClosestPointOnSurface(v(1e30,0,0)) end))
clone:Destroy();assert(not pcall(function() clone:GetClosestPointOnSurface(v(0,0,0)) end))
p.Size=v(8,6,8);near(p:GetClosestPointOnSurface(f:PointToWorldSpace(v(9,-9,6))),f:PointToWorldSpace(v(4,-3,4)),"live size")
print("LOCAL_CLOSEST_POINT_OK")
"""};
scene.Scripts.Add(lua);var logs=new List<string>();new LuaXRuntime(scene,output:logs.Add).Run(lua.Id);
if(!logs.Contains("LOCAL_CLOSEST_POINT_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
var restored=JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(scene,GameProjectStore.JsonOptions),GameProjectStore.JsonOptions)!;GameProjectStore.EnsureProject(restored);
var reload=new GameScript{Source="""
local p=workspace.QueryBox;local f=p.CFrame
local q=p:GetClosestPointOnSurface(f:PointToWorldSpace(Vector3.new(10,0,0)))
assert((q-f:PointToWorldSpace(Vector3.new(4,0,0))).Magnitude<.0005)
local w=workspace.QueryWedge;local q2=w:GetClosestPointOnSurface(w.CFrame:PointToWorldSpace(Vector3.new(0,2,-2)))
assert((q2-w.CFrame.Position).Magnitude<.0005)
print("LOCAL_CLOSEST_POINT_RELOAD_OK")
"""};
restored.Scripts.Clear();restored.Scripts.Add(reload);logs.Clear();new LuaXRuntime(restored,output:logs.Add).Run(reload.Id);
if(!logs.Contains("LOCAL_CLOSEST_POINT_RELOAD_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LOCAL_CLOSEST_POINT_OK");Console.WriteLine("LOCAL_CLOSEST_POINT_RELOAD_OK");

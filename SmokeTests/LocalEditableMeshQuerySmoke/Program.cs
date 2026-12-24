using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
var module=new SceneNode{Type="ModuleScript",Name="EditableMeshQueryState"};
scene.ReplicatedStorage.Children.Add(module);
scene.Scripts.Add(new GameScript{Id=module.Id,Name=module.Name,Source="return {}"});
var lua=new GameScript{Source="""
local m=game.AssetService:CreateEditableMesh()
assert(type(m.RaycastLocal)=="function","editable mesh local ray query missing")
local function near(a,b,epsilon) assert((a-b).Magnitude<(epsilon or .0001),"vector mismatch") end
local function bad(fn) assert(not pcall(fn)) end
assert(m:RaycastLocal(Vector3.zero,Vector3.new(0,0,10))==nil)
assert(m:FindClosestPointOnSurface(Vector3.zero)==nil and m:FindClosestVertex(Vector3.zero)==nil)
assert(#m:FindVerticesWithinSphere(Vector3.zero,1)==0)
local function triangle(z)
    local a=m:AddVertex(Vector3.new(0,0,z))
    local b=m:AddVertex(Vector3.new(4,0,z))
    local c=m:AddVertex(Vector3.new(0,4,z))
    return m:AddTriangle(a,b,c),a,b,c
end
local low,a,b,c=triangle(0)
local high,d,e,f=triangle(2)
local function hit(o,dir,want,point,weights,va,vb,vc)
    local id,p,w,x,y,z=m:RaycastLocal(o,dir)
    assert(id==want and x==va and y==vb and z==vc)
    near(p,point);near(w,weights)
    near(m:GetPosition(x)*w.X+m:GetPosition(y)*w.Y+m:GetPosition(z)*w.Z,p)
end
hit(Vector3.new(1,1,5),Vector3.new(0,0,-10),high,Vector3.new(1,1,2),Vector3.new(.5,.25,.25),d,e,f)
hit(Vector3.new(1,1,-1),Vector3.new(0,0,10),low,Vector3.new(1,1,0),Vector3.new(.5,.25,.25),a,b,c)
hit(Vector3.new(2,2,5),Vector3.new(0,0,-3),high,Vector3.new(2,2,2),Vector3.new(0,.5,.5),d,e,f)
hit(Vector3.new(0,0,5),Vector3.new(0,0,-3),high,Vector3.new(0,0,2),Vector3.new(1,0,0),d,e,f)
hit(Vector3.new(1,1,2),Vector3.new(0,0,-1),high,Vector3.new(1,1,2),Vector3.new(.5,.25,.25),d,e,f)
assert(m:RaycastLocal(Vector3.new(1,1,5),Vector3.new(0,0,-2.9))==nil)
assert(m:RaycastLocal(Vector3.new(1,1,5),Vector3.new(0,0,10))==nil)
assert(m:RaycastLocal(Vector3.new(5,5,5),Vector3.new(0,0,-10))==nil)
assert(m:RaycastLocal(Vector3.new(1,1,2),Vector3.new(1,0,0))==nil)
assert(m:RaycastLocal(Vector3.new(1,1,2),Vector3.zero)==nil)
local face,p,w,x,y,z=m:FindClosestPointOnSurface(Vector3.new(1,1,1))
assert(face==low and x==a and y==b and z==c);near(p,Vector3.new(1,1,0));near(w,Vector3.new(.5,.25,.25))
m:RemoveFace(high)
hit(Vector3.new(1,1,5),Vector3.new(0,0,-10),low,Vector3.new(1,1,0),Vector3.new(.5,.25,.25),a,b,c)
face,p,w=m:FindClosestPointOnSurface(Vector3.new(3,3,1));assert(face==low);near(p,Vector3.new(2,2,0));near(w,Vector3.new(0,.5,.5))
face,p,w=m:FindClosestPointOnSurface(Vector3.new(6,-2,1));assert(face==low);near(p,Vector3.new(4,0,0));near(w,Vector3.new(0,1,0))
local unused=m:AddVertex(Vector3.new(7,7,7))
assert(m:FindClosestVertex(Vector3.new(7,7,7))==unused)
assert(m:FindClosestVertex(Vector3.new(2,0,0))==a)
local result=m:FindVerticesWithinSphere(Vector3.new(7,7,7),0)
assert(#result==1 and result[1]==unused)
result[1]=0;assert(m:FindVerticesWithinSphere(Vector3.new(7,7,7),0)[1]==unused)
m:RemoveUnused();assert(m:FindClosestVertex(Vector3.new(7,7,7))~=unused)
local sphere=m:FindVerticesWithinSphere(Vector3.zero,4)
assert(#sphere==3 and sphere[1]==a and sphere[2]==b and sphere[3]==c)
bad(function() m:RaycastLocal({},Vector3.zero) end)
bad(function() m:RaycastLocal(Vector3.zero,Vector3.new(math.huge,0,0)) end)
bad(function() m:FindVerticesWithinSphere(Vector3.zero,-1) end)
bad(function() m:FindVerticesWithinSphere(Vector3.zero,math.huge) end)
bad(function() m:FindClosestVertex({}) end)
bad(function() m:FindClosestPointOnSurface(Vector3.zero,Vector3.zero) end)
for i=1,36 do
    m:Clear()
    local pa=Vector3.new(i*2,-i,i*.5)
    local pb=pa+Vector3.new(3,i*.1,1)
    local pc=pa+Vector3.new(-1,4,i*.05)
    a=m:AddVertex(pa);b=m:AddVertex(pb);c=m:AddVertex(pc)
    face=m:AddTriangle(a,b,c)
    local expected=pa*.2+pb*.3+pc*.5
    local normal=(pb-pa):Cross(pc-pa).Unit
    local got,point,weights,va,vb,vc=m:RaycastLocal(expected+normal*3,-normal*6)
    assert(got==face and va==a and vb==b and vc==c)
    near(point,expected,.0002);near(weights,Vector3.new(.2,.3,.5),.0002)
    got,point,weights=m:FindClosestPointOnSurface(expected-normal*2)
    assert(got==face);near(point,expected,.0002);near(weights,Vector3.new(.2,.3,.5),.0002)
end
m:Clear()
low,a,b,c=triangle(0)
m:SetPosition(a,Vector3.new(0,0,3));m:SetPosition(b,Vector3.new(4,0,3));m:SetPosition(c,Vector3.new(0,4,3))
hit(Vector3.new(1,1,5),Vector3.new(0,0,-5),low,Vector3.new(1,1,3),Vector3.new(.5,.25,.25),a,b,c)
local state=require(game.ReplicatedStorage.EditableMeshQueryState)
state.mesh=m
local dead=game.AssetService:CreateEditableMesh();dead:Destroy()
bad(function() dead:RaycastLocal(Vector3.zero,Vector3.one) end)
print("LOCAL_EDITABLE_MESH_QUERY_OK")
"""};
scene.Scripts.Add(lua);var logs=new List<string>();var runtime=new LuaXRuntime(scene,output:logs.Add);runtime.Run(lua.Id);
if(!logs.Contains("LOCAL_EDITABLE_MESH_QUERY_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
lua.Source="""
local state=require(game.ReplicatedStorage.EditableMeshQueryState)
assert(not pcall(function() state.mesh:RaycastLocal(Vector3.zero,Vector3.one) end))
assert(not pcall(function() state.mesh:FindClosestVertex(Vector3.zero) end))
print("LOCAL_EDITABLE_MESH_QUERY_RESET_OK")
""";
logs.Clear();runtime.RunAll();
if(!logs.Contains("LOCAL_EDITABLE_MESH_QUERY_RESET_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LOCAL_EDITABLE_MESH_QUERY_OK");Console.WriteLine("LOCAL_EDITABLE_MESH_QUERY_RESET_OK");

using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
var module=new SceneNode{Type="ModuleScript",Name="EditableMeshState"};
scene.ReplicatedStorage.Children.Add(module);
scene.Scripts.Add(new GameScript{Id=module.Id,Name=module.Name,Source="return {}"});
var lua=new GameScript{Source="""
local a=game:GetService("AssetService")
assert(type(a.CreateEditableMesh)=="function","local editable mesh creation missing")
local m=a:CreateEditableMesh()
assert(typeof(m)=="EditableMesh" and m:IsA("Object") and m:IsA("EditableMesh") and not m:IsA("Instance"))
assert(m.FixedSize==false and m.Parent==nil and m:GetSize()==Vector3.zero and m:GetCenter()==Vector3.zero)
assert(Instance.new("EditableMesh")==nil)
local meta=game:GetService("ReflectionService"):GetClass("EditableMesh")
assert(meta.Name=="EditableMesh" and meta.Superclass=="Object" and not meta.Serialized)
local function bad(fn) assert(not pcall(fn)) end
bad(function() m.FixedSize=true end)
bad(function() a:CreateEditableMesh({FixedSize=true}) end)
bad(function() m:AddVertex({X=1,Y=2,Z=3}) end)
bad(function() m:AddVertex(Vector3.new(math.huge,0,0)) end)
local v1=m:AddVertex(Vector3.new(-2,-1,0))
local v2=m:AddVertex(Vector3.new(2,-1,0))
local v3=m:AddVertex(Vector3.new(2,3,0))
local v4=m:AddVertex(Vector3.new(-2,3,0))
local unused=m:AddVertex(Vector3.new(8,9,10))
assert(v1~=v2 and v2~=v3 and #m:GetVertices()==5)
local f1=m:AddTriangle(v1,v2,v3)
local f2=m:AddTriangle(v1,v3,v4)
assert(f1~=f2 and f1~=v1 and #m:GetFaces()==2)
local corners=m:GetFaceVertices(f1)
assert(corners[1]==v1 and corners[2]==v2 and corners[3]==v3)
corners[1]=0
assert(m:GetFaceVertices(f1)[1]==v1)
local verts=m:GetVertices(); verts[1]=0; assert(m:GetVertices()[1]~=0)
assert(m:GetPosition(v2)==Vector3.new(2,-1,0))
assert(m:GetSize()==Vector3.new(10,10,10) and m:GetCenter()==Vector3.new(3,4,5))
bad(function() m:AddTriangle(v1,v1,v3) end)
bad(function() m:AddTriangle(v1,v2,1234567) end)
bad(function() m:GetPosition(f1) end)
bad(function() m:GetFaceVertices(v1) end)
local other=a:CreateEditableMesh({})
local foreign=other:AddVertex(Vector3.new(0,0,0))
bad(function() m:AddTriangle(v1,v2,foreign) end)
assert(#m:GetFaces()==2)
local col2=other:AddVertex(Vector3.new(1,0,0))
local col3=other:AddVertex(Vector3.new(2,0,0))
bad(function() other:AddTriangle(foreign,col2,col3) end)
assert(#other:GetFaces()==0)
bad(function() m:SetPosition(v2,Vector3.new(-2,-1,0)) end)
assert(m:GetPosition(v2)==Vector3.new(2,-1,0))
m:SetPosition(v2,Vector3.new(3,-1,1))
assert(m:GetPosition(v2)==Vector3.new(3,-1,1))
local neighbors=m:GetAdjacentFaces(f1)
assert(#neighbors==1 and neighbors[1]==f2)
local adjacent=m:GetAdjacentVertices(v3)
local seen={}; for _,id in ipairs(adjacent) do seen[id]=true end
assert(#adjacent==3 and seen[v1] and seen[v2] and seen[v4])
m:RemoveFace(f1)
assert(#m:GetFaces()==1 and #m:GetVertices()==5)
bad(function() m:RemoveFace(f1) end)
local removed=m:RemoveUnused()
assert(#removed==2)
local removedSet={};for _,id in ipairs(removed) do removedSet[id]=true end
assert(removedSet[unused] and removedSet[v2])
assert(#m:GetVertices()==3 and m:GetSize()==Vector3.new(4,4,0) and m:GetCenter()==Vector3.new(0,1,0))
bad(function() m:GetPosition(v2) end)
local newId=m:AddVertex(Vector3.new(0,0,5))
assert(newId~=v2 and newId~=unused)
m:Clear()
assert(#m:GetVertices()==0 and #m:GetFaces()==0 and m:GetCenter()==Vector3.zero)
bad(function() m:GetPosition(v1) end)
assert(m:AddVertex(Vector3.zero)~=v1)
m:Destroy();m:Destroy()
bad(function() m:GetVertices() end)
bad(function() m:AddVertex(Vector3.zero) end)
other:Destroy()
local meshes={}
for i=1,32 do meshes[i]=a:CreateEditableMesh();assert(meshes[i]) end
assert(a:CreateEditableMesh()==nil)
meshes[1]:Destroy();meshes[1]=a:CreateEditableMesh();assert(meshes[1])
for i=1,2 do
    for k=1,4096 do meshes[i]:AddVertex(Vector3.new(k,0,0)) end
end
bad(function() meshes[1]:AddVertex(Vector3.zero) end)
bad(function() meshes[3]:AddVertex(Vector3.zero) end)
assert(#meshes[1]:GetVertices()==4096 and #meshes[3]:GetVertices()==0)
meshes[1]:Clear()
assert(meshes[3]:AddVertex(Vector3.zero))
meshes[2]:Clear();meshes[3]:Clear()
local grid={}
for y=0,46 do for x=0,46 do grid[y*47+x+1]=meshes[1]:AddVertex(Vector3.new(x,y,0)) end end
local count=0
for y=0,45 do
    for x=0,45 do
        local i=y*47+x+1
        if count<4096 then meshes[1]:AddTriangle(grid[i],grid[i+1],grid[i+47]);count=count+1 end
        if count<4096 then meshes[1]:AddTriangle(grid[i+1],grid[i+48],grid[i+47]);count=count+1 end
    end
end
assert(#meshes[1]:GetFaces()==4096 and #meshes[1]:GetVertices()==2209)
bad(function() meshes[1]:AddTriangle(grid[2159],grid[2160],grid[2206]) end)
assert(#meshes[1]:GetFaces()==4096 and #meshes[1]:GetVertices()==2209)
local id=meshes[1]:GetFaces()[1];meshes[1]:RemoveFace(id)
assert(meshes[1]:AddTriangle(grid[2159],grid[2160],grid[2206])~=id)
for _,mesh in ipairs(meshes) do mesh:Destroy() end
local state=require(game.ReplicatedStorage.EditableMeshState)
state.mesh=a:CreateEditableMesh();state.id=state.mesh:AddVertex(Vector3.zero)
print("LOCAL_EDITABLE_MESH_OK")
"""};
scene.Scripts.Add(lua);
var logs=new List<string>();var runtime=new LuaXRuntime(scene,output:logs.Add);runtime.Run(lua.Id);
if(!logs.Contains("LOCAL_EDITABLE_MESH_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
lua.Source="""
local state=require(game.ReplicatedStorage.EditableMeshState)
assert(not pcall(function() state.mesh:GetPosition(state.id) end))
local m=game.AssetService:CreateEditableMesh()
assert(m:AddVertex(Vector3.zero)~=state.id)
print("LOCAL_EDITABLE_MESH_RESET_OK")
""";
logs.Clear();runtime.RunAll();
if(!logs.Contains("LOCAL_EDITABLE_MESH_RESET_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LOCAL_EDITABLE_MESH_OK");Console.WriteLine("LOCAL_EDITABLE_MESH_RESET_OK");

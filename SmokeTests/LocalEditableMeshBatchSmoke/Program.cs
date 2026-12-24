using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
var module=new SceneNode{Type="ModuleScript",Name="MeshBatchState"};
scene.ReplicatedStorage.Children.Add(module);
scene.Scripts.Add(new GameScript{Id=module.Id,Name=module.Name,Source="return {}"});
var lua=new GameScript{Source="""
local a=game.AssetService
local m=a:CreateEditableMesh()
assert(type(m.BatchGetValues)=="function" and type(m.BatchSetValues)=="function" and type(m.BatchGetFaceAttributes)=="function" and type(m.BatchGetVertexAttributes)=="function","editable mesh batch position/attribute methods missing")
local e=Enum.MeshAttribute
local function bad(fn) assert(not pcall(fn)) end
local x=m:AddVertex(Vector3.new(0,0,0));local y=m:AddVertex(Vector3.new(4,0,0));local z=m:AddVertex(Vector3.new(0,4,0));local w=m:AddVertex(Vector3.new(0,0,4));local unused=m:AddVertex(Vector3.new(9,9,9))
local f1=m:AddTriangle(x,y,z);local f2=m:AddTriangle(x,z,w)
local values,alpha=m:BatchGetValues({w,x,y,x})
assert(#values==4 and values[1]==Vector3.new(0,0,4) and values[2]==Vector3.zero and values[3]==Vector3.new(4,0,0) and values[4]==Vector3.zero and alpha==nil)
values[1]=Vector3.zero;assert(m:GetPosition(w)==Vector3.new(0,0,4))
local empty,none=m:BatchGetValues({});assert(#empty==0 and none==nil)
local faces=m:BatchGetFaceAttributes(e.Vertex,{f2,f1,f2})
assert(#faces==3 and faces[1][1]==x and faces[1][2]==z and faces[1][3]==w and faces[2][2]==y and faces[3][3]==w)
faces[1][1]=0;assert(m:GetFaceVertices(f2)[1]==x and m:BatchGetFaceAttributes(e.Vertex,{f2})[1][1]==x)
local incidence=m:BatchGetVertexAttributes(e.Face,{unused,z,y,x,z})
assert(#incidence==5 and #incidence[1]==0 and #incidence[2]==2 and incidence[2][1]==f1 and incidence[2][2]==f2 and incidence[3][1]==f1 and #incidence[4]==2 and incidence[5][2]==f2)
incidence[2][1]=0;assert(m:BatchGetVertexAttributes(e.Face,{z})[1][1]==f1)
assert(#m:BatchGetFaceAttributes(e.Vertex,{})==0 and #m:BatchGetVertexAttributes(e.Face,{})==0)
local foreignMesh=a:CreateEditableMesh();local foreign=foreignMesh:AddVertex(Vector3.zero)
bad(function() m:BatchGetValues({x,f1}) end)
bad(function() m:BatchGetValues({foreign}) end)
bad(function() m:BatchGetValues({[1]=x,[3]=y}) end)
bad(function() m:BatchGetValues({x,extra=y}) end)
bad(function() m:BatchGetFaceAttributes(e.Face,{f1}) end)
bad(function() m:BatchGetFaceAttributes(e.Normal,{f1}) end)
bad(function() m:BatchGetFaceAttributes(e.Vertex,{x}) end)
bad(function() m:BatchGetVertexAttributes(e.Vertex,{x}) end)
bad(function() m:BatchGetVertexAttributes(e.UV,{x}) end)
bad(function() m:BatchGetVertexAttributes(e.Face,{f1}) end)
local prior=m:GetPosition(y)
bad(function() m:BatchSetValues({y,z},{Vector3.new(5,0,0)}) end)
assert(m:GetPosition(y)==prior)
bad(function() m:BatchSetValues({y,z},{Vector3.new(5,0,0),{}}) end)
assert(m:GetPosition(y)==prior)
bad(function() m:BatchSetValues({y,z},{Vector3.new(5,0,0),Vector3.new(math.huge,0,0)}) end)
assert(m:GetPosition(y)==prior)
m:BatchSetValues({y,z,y},{Vector3.new(5,0,0),Vector3.new(0,5,0),Vector3.new(6,0,0)})
assert(m:GetPosition(y)==Vector3.new(6,0,0) and m:GetPosition(z)==Vector3.new(0,5,0))
bad(function() m:BatchSetValues({y,foreign,z},{Vector3.new(7,0,0),Vector3.one,Vector3.new(0,6,0)}) end)
assert(m:GetPosition(y)==Vector3.new(7,0,0) and m:GetPosition(z)==Vector3.new(0,5,0))
bad(function() m:BatchSetValues({y,f1,z},{Vector3.new(8,0,0),Vector3.one,Vector3.new(0,6,0)}) end)
assert(m:GetPosition(y)==Vector3.new(8,0,0) and m:GetPosition(z)==Vector3.new(0,5,0))
bad(function() m:BatchSetValues({y,z,w},{Vector3.new(9,0,0),Vector3.zero,Vector3.new(0,0,5)}) end)
assert(m:GetPosition(y)==Vector3.new(9,0,0) and m:GetPosition(z)==Vector3.new(0,5,0) and m:GetPosition(w)==Vector3.new(0,0,4))
m:BatchSetValues({},{});assert(#m:GetVertices()==5)
local face,point=m:RaycastLocal(Vector3.new(8,0,5),Vector3.new(0,0,-10))
assert(face==f1 and (point-Vector3.new(8,0,0)).Magnitude<.0001)
local fixed=a:CreateEditableMeshAsync(Content.fromObject(m))
local fv=fixed:GetVertices();assert(fixed.FixedSize)
fixed:BatchSetValues({fv[2],fv[3]},{Vector3.new(13,0,0),Vector3.new(0,7,0)})
assert(fixed:BatchGetValues({fv[2]})[1]==Vector3.new(13,0,0) and m:GetPosition(y)==Vector3.new(9,0,0))
fixed:Destroy();foreignMesh:Destroy()
m:RemoveFace(f1)
assert(#m:BatchGetVertexAttributes(e.Face,{y})[1]==0)
bad(function() m:BatchGetFaceAttributes(e.Vertex,{f1}) end)
m:RemoveUnused()
bad(function() m:BatchGetValues({unused}) end)
m:Destroy()
bad(function() m:BatchGetValues({}) end)
local large=a:CreateEditableMesh()
local v1=large:AddVertex(Vector3.zero);local v2=large:AddVertex(Vector3.new(1,0,0));local v3=large:AddVertex(Vector3.new(0,1,0))
for i=1,4096 do large:AddTriangle(v1,v2,v3) end
local repeats={};for i=1,17 do repeats[i]=v1 end
bad(function() large:BatchGetVertexAttributes(e.Face,repeats) end)
assert(#large:BatchGetVertexAttributes(e.Face,{v1})[1]==4096)
local tooMany={};for i=1,8193 do tooMany[i]=v1 end
bad(function() large:BatchGetValues(tooMany) end)
assert(large:BatchGetValues({v2})[1]==Vector3.new(1,0,0))
local state=require(game.ReplicatedStorage.MeshBatchState);state.mesh=large;state.vertex=v1
print("LOCAL_EDITABLE_MESH_BATCH_OK")
"""};
scene.Scripts.Add(lua);var logs=new List<string>();var runtime=new LuaXRuntime(scene,output:logs.Add);runtime.Run(lua.Id);
if(!logs.Contains("LOCAL_EDITABLE_MESH_BATCH_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
lua.Source="""
local state=require(game.ReplicatedStorage.MeshBatchState)
assert(not pcall(function() state.mesh:BatchGetValues({state.vertex}) end))
assert(not pcall(function() state.mesh:BatchSetValues({}, {}) end))
print("LOCAL_EDITABLE_MESH_BATCH_RESET_OK")
""";
logs.Clear();runtime.RunAll();
if(!logs.Contains("LOCAL_EDITABLE_MESH_BATCH_RESET_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LOCAL_EDITABLE_MESH_BATCH_OK");Console.WriteLine("LOCAL_EDITABLE_MESH_BATCH_RESET_OK");

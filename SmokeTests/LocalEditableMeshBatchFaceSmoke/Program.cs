using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
var module=new SceneNode{Type="ModuleScript",Name="BatchFaceState"};
scene.ReplicatedStorage.Children.Add(module);
scene.Scripts.Add(new GameScript{Id=module.Id,Name=module.Name,Source="return {}"});
var lua=new GameScript{Source="""
local a=game.AssetService
local m=a:CreateEditableMesh()
assert(type(m.BatchSetFaceAttributes)=="function","editable mesh batch face setter missing")
local e=Enum.MeshAttribute
local function bad(fn) assert(not pcall(fn)) end
local v=m:BatchAdd(e.Vertex,{Vector3.zero,Vector3.new(4,0,0),Vector3.new(0,4,0),Vector3.new(0,0,4),Vector3.new(4,4,0),Vector3.new(2,0,0)})
local x,y,z,w,u,c=table.unpack(v)
local f=m:BatchAdd(e.Face,{{x,y,z},{x,z,w},{y,u,z}})
local f1,f2,f3=table.unpack(f)
local function same(face,a,b,c)
    local t=m:GetFaceVertices(face);assert(#t==3 and t[1]==a and t[2]==b and t[3]==c)
end
local status,original=a:CreateDataModelContentAsync(Content.fromObject(m))
assert(status==Enum.CreateContentResult.Success)
local hit=m:RaycastLocal(Vector3.new(1,1,-1),Vector3.new(0,0,6));assert(hit==f1)
local rows={{x,y,w},{w,z,x}}
m:BatchSetFaceAttributes({f1,f2},rows)
rows[1][1]=0
same(f1,x,y,w);same(f2,w,z,x);same(f3,y,u,z)
assert(#m:GetFaces()==3 and #m:GetVertices()==6 and #m:GetVertexFaces(w)==2)
assert(m:RaycastLocal(Vector3.new(1,1,-1),Vector3.new(0,0,6))==nil)
local get=m:BatchGetFaceAttributes(e.Vertex,{f2,f1})
assert(get[1][1]==w and get[1][2]==z and get[2][3]==w)
bad(function() m:BatchSetFaceAttributes({f1,f2},{{x,y,z}}) end)
bad(function() m:BatchSetFaceAttributes({f1,f2},{{x,y,z},{x,z,w,u}}) end)
bad(function() m:BatchSetFaceAttributes({f1,f2},{{x,y,z},{[1]=x,[3]=z,[4]=w}}) end)
bad(function() m:BatchSetFaceAttributes({f1,f2},{{x,y,z},{x,z,0}}) end)
bad(function() m:BatchSetFaceAttributes({[1]=f1,[3]=f2},{{x,y,z},{x,z,w}}) end)
bad(function() m:BatchSetFaceAttributes(e.Vertex,{f1},{{x,y,z}}) end)
same(f1,x,y,w);same(f2,w,z,x)
local other=a:CreateEditableMesh();local ov=other:BatchAdd(e.Vertex,{Vector3.zero,Vector3.new(1,0,0),Vector3.new(0,1,0)})
local foreignFace=other:AddFace(ov[1],ov[2],ov[3])
bad(function() m:BatchSetFaceAttributes({f1,foreignFace,f3},{{x,y,z},{x,y,z},{x,z,w}}) end)
same(f1,x,y,z);same(f2,w,z,x);same(f3,y,u,z)
assert(m:RaycastLocal(Vector3.new(1,1,-1),Vector3.new(0,0,6))==f1)
bad(function() m:BatchSetFaceAttributes({f1,f2,f3},{{x,y,w},{x,z,ov[1]},{x,z,w}}) end)
same(f1,x,y,w);same(f2,w,z,x);same(f3,y,u,z)
bad(function() m:BatchSetFaceAttributes({f1,f2,f3},{{x,y,z},{x,y,c},{x,z,w}}) end)
same(f1,x,y,z);same(f2,w,z,x);same(f3,y,u,z)
bad(function() m:BatchSetFaceAttributes({f1,f2},{{x,y,w},{x,z,f1}}) end)
same(f1,x,y,w);same(f2,w,z,x)
m:BatchSetFaceAttributes({f1,f1},{{x,y,w},{z,y,x}})
same(f1,z,y,x)
assert(m:GetFaces()[1]==f1 and #m:GetFaces()==3 and #m:GetVertices()==6)
m:BatchSetFaceAttributes({}, {})
same(f1,z,y,x)
local fixed=a:CreateEditableMeshAsync(Content.fromObject(m))
local fv=fixed:GetVertices();local ff=fixed:GetFaces()
bad(function() fixed:BatchSetFaceAttributes({ff[1]},{{fv[1],fv[2],fv[3]}}) end)
assert(fixed:GetFaceVertices(ff[1])[1]==fv[3]);fixed:Destroy()
local restored=a:CreateEditableMeshAsync(original,{FixedSize=false})
local rv=restored:GetVertices();local rf=restored:GetFaces()
assert(restored:GetFaceVertices(rf[1])[1]==rv[1] and restored:GetFaceVertices(rf[1])[3]==rv[3])
restored:BatchSetFaceAttributes({rf[1]},{{rv[1],rv[2],rv[4]}})
assert(restored:GetFaceVertices(rf[1])[3]==rv[4]);same(f1,z,y,x)
restored:Destroy()
m:RemoveFace(f3)
bad(function() m:BatchSetFaceAttributes({f1,f3},{{x,y,w},{x,y,z}}) end)
same(f1,x,y,w);same(f2,w,z,x)
local removed=m:RemoveUnused();assert(#removed==2)
bad(function() m:BatchSetFaceAttributes({f1},{{x,y,c}}) end)
same(f1,x,y,w)
local tooMany={};local manyRows={};for i=1,8193 do tooMany[i]=f1;manyRows[i]={x,y,z} end
bad(function() m:BatchSetFaceAttributes(tooMany,manyRows) end)
same(f1,x,y,w)
other:Destroy()
local state=require(game.ReplicatedStorage.BatchFaceState);state.mesh=m;state.face=f1;state.vertices={x,y,z}
print("LOCAL_EDITABLE_MESH_BATCH_FACE_OK")
"""};
scene.Scripts.Add(lua);var logs=new List<string>();var runtime=new LuaXRuntime(scene,output:logs.Add);runtime.Run(lua.Id);
if(!logs.Contains("LOCAL_EDITABLE_MESH_BATCH_FACE_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
lua.Source="""
local state=require(game.ReplicatedStorage.BatchFaceState)
assert(not pcall(function() state.mesh:BatchSetFaceAttributes({state.face},{state.vertices}) end))
print("LOCAL_EDITABLE_MESH_BATCH_FACE_RESET_OK")
""";
logs.Clear();runtime.RunAll();
if(!logs.Contains("LOCAL_EDITABLE_MESH_BATCH_FACE_RESET_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LOCAL_EDITABLE_MESH_BATCH_FACE_OK");Console.WriteLine("LOCAL_EDITABLE_MESH_BATCH_FACE_RESET_OK");

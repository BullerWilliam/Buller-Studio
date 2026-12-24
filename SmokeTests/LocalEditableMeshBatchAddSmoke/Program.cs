using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
var module=new SceneNode{Type="ModuleScript",Name="BatchAddState"};
scene.ReplicatedStorage.Children.Add(module);
scene.Scripts.Add(new GameScript{Id=module.Id,Name=module.Name,Source="return {}"});
var lua=new GameScript{Source="""
local a=game.AssetService
local m=a:CreateEditableMesh()
assert(type(m.BatchAdd)=="function" and type(m.AddFace)=="function","editable mesh batch creation missing")
local e=Enum.MeshAttribute
local function bad(fn) assert(not pcall(fn)) end
local points={Vector3.zero,Vector3.new(4,0,0),Vector3.new(0,4,0),Vector3.new(0,0,4)}
local v=m:BatchAdd(e.Vertex,points)
assert(#v==4 and #m:GetVertices()==4 and v[1]~=v[2] and v[2]~=v[3])
for i=1,4 do assert(m:GetPosition(v[i])==points[i]) end
points[1]=Vector3.one;assert(m:GetPosition(v[1])==Vector3.zero)
assert(#m:BatchAdd(e.Vertex,{})==0 and #m:BatchAdd(e.Face,{})==0)
local faces=m:BatchAdd(e.Face,{{v[1],v[2],v[3]},{v[1],v[3],v[4]}})
assert(#faces==2 and #m:GetFaces()==2 and faces[1]~=faces[2])
local f3=m:AddFace(v[2],v[3],v[4])
assert(#m:GetFaces()==3 and f3~=faces[1] and f3~=faces[2])
local corners=m:BatchGetFaceAttributes(e.Vertex,{faces[2],f3})
assert(corners[1][1]==v[1] and corners[1][2]==v[3] and corners[1][3]==v[4] and corners[2][1]==v[2])
assert(#m:GetVertexFaces(v[3])==3)
local hit,p=m:RaycastLocal(Vector3.new(1,1,-1),Vector3.new(0,0,5))
assert(hit==faces[1] and (p-Vector3.new(1,1,0)).Magnitude<.0001)
bad(function() m:AddFace(v[1],v[2],v[3],v[4]) end)
bad(function() m:BatchAdd(e.Normal,{Vector3.one}) end)
bad(function() m:BatchAdd(e.UV,{Vector2.one}) end)
bad(function() m:BatchAdd(e.Color,{Color3.new()}) end)
bad(function() m:BatchAdd(e.Vertex,{Vector3.one,{}}) end)
bad(function() m:BatchAdd(e.Vertex,{[1]=Vector3.one,[3]=Vector3.zero}) end)
bad(function() m:BatchAdd(e.Face,{{v[1],v[2],v[3]},{v[1],v[2],v[3],v[4]}}) end)
bad(function() m:BatchAdd(e.Face,{{v[1],v[2],v[3]}, {[1]=v[1],[3]=v[2],[4]=v[3]}}) end)
assert(#m:GetVertices()==4 and #m:GetFaces()==3)
local other=a:CreateEditableMesh();local foreign=other:AddVertex(Vector3.one)
bad(function() m:BatchAdd(e.Face,{{v[2],v[3],v[4]},{v[1],v[2],foreign},{v[1],v[3],v[4]}}) end)
assert(#m:GetFaces()==4)
local newlyAdded=m:GetFaces()[4]
assert(m:GetFaceVertices(newlyAdded)[1]==v[2])
bad(function() m:BatchAdd(e.Face,{{v[1],v[2],v[3]},{v[1],v[1],v[3]},{v[1],v[3],v[4]}}) end)
assert(#m:GetFaces()==5)
local fixed=a:CreateEditableMeshAsync(Content.fromObject(m))
assert(fixed.FixedSize and #fixed:GetFaces()==5 and #fixed:GetVertices()==4)
local fv=fixed:GetVertices()
bad(function() fixed:BatchAdd(e.Vertex,{Vector3.one}) end)
bad(function() fixed:BatchAdd(e.Face,{{fv[1],fv[2],fv[3]}}) end)
bad(function() fixed:AddFace(fv[1],fv[2],fv[3]) end)
assert(#fixed:GetFaces()==5 and #fixed:GetVertices()==4)
fixed:Destroy();other:Destroy();m:Destroy()
local full=a:CreateEditableMesh();local many={}
for i=1,4095 do many[i]=Vector3.new(i,i%2,0) end
local fullIds=full:BatchAdd(e.Vertex,many)
assert(#fullIds==4095 and #full:GetVertices()==4095)
bad(function() full:BatchAdd(e.Vertex,{Vector3.one,Vector3.zero}) end)
assert(#full:GetVertices()==4095)
assert(#full:BatchAdd(e.Vertex,{Vector3.one})==1 and #full:GetVertices()==4096)
local otherFull=a:CreateEditableMesh();local otherIds=otherFull:BatchAdd(e.Vertex,many)
assert(#otherIds==4095)
bad(function() otherFull:BatchAdd(e.Face,{{otherIds[1],otherIds[2],otherIds[3]},{otherIds[1],otherIds[2],otherIds[3]}}) end)
assert(#otherFull:GetFaces()==0)
assert(#otherFull:BatchAdd(e.Face,{{otherIds[1],otherIds[2],otherIds[3]}})==1)
local third=a:CreateEditableMesh()
bad(function() third:BatchAdd(e.Vertex,{Vector3.zero}) end)
assert(#third:GetVertices()==0)
full:Clear();otherFull:Destroy();third:Destroy()
local small=full:BatchAdd(e.Vertex,{Vector3.zero,Vector3.new(1,0,0),Vector3.new(0,1,0)})
local triangles={}
for i=1,4096 do triangles[i]={small[1],small[2],small[3]} end
local ids=full:BatchAdd(e.Face,triangles)
assert(#ids==4096 and #full:GetFaces()==4096 and #full:GetVertices()==3)
bad(function() full:BatchAdd(e.Face,{{small[1],small[2],small[3]}}) end)
assert(#full:GetFaces()==4096)
full:RemoveFace(ids[1]);local freshId=full:AddFace(small[1],small[2],small[3]);assert(freshId~=ids[1] and #full:GetFaces()==4096)
local state=require(game.ReplicatedStorage.BatchAddState);state.mesh=full
print("LOCAL_EDITABLE_MESH_BATCH_ADD_OK")
"""};
scene.Scripts.Add(lua);var logs=new List<string>();var runtime=new LuaXRuntime(scene,output:logs.Add);runtime.Run(lua.Id);
if(!logs.Contains("LOCAL_EDITABLE_MESH_BATCH_ADD_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
lua.Source="""
local state=require(game.ReplicatedStorage.BatchAddState)
assert(not pcall(function() state.mesh:BatchAdd(Enum.MeshAttribute.Vertex,{Vector3.one}) end))
local fresh=game.AssetService:CreateEditableMesh()
assert(#fresh:BatchAdd(Enum.MeshAttribute.Vertex,{Vector3.one})==1)
print("LOCAL_EDITABLE_MESH_BATCH_ADD_RESET_OK")
""";
logs.Clear();runtime.RunAll();
if(!logs.Contains("LOCAL_EDITABLE_MESH_BATCH_ADD_RESET_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LOCAL_EDITABLE_MESH_BATCH_ADD_OK");Console.WriteLine("LOCAL_EDITABLE_MESH_BATCH_ADD_RESET_OK");

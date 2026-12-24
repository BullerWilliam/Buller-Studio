using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
var module=new SceneNode{Type="ModuleScript",Name="MeshTopologyState"};
scene.ReplicatedStorage.Children.Add(module);
scene.Scripts.Add(new GameScript{Id=module.Id,Name=module.Name,Source="return {}"});
var lua=new GameScript{Source="""
local a=game.AssetService
local m=a:CreateEditableMesh()
assert(type(m.SetFaceVertices)=="function" and type(m.BatchRemove)=="function" and type(m.GetVertexFaces)=="function","editable mesh stable topology methods missing")
local function bad(fn) assert(not pcall(fn)) end
local v1=m:AddVertex(Vector3.new(0,0,0))
local v2=m:AddVertex(Vector3.new(4,0,0))
local v3=m:AddVertex(Vector3.new(0,4,0))
local v4=m:AddVertex(Vector3.new(0,0,4))
local v5=m:AddVertex(Vector3.new(2,0,0))
local f1=m:AddTriangle(v1,v2,v3)
local f2=m:AddTriangle(v1,v3,v4)
local f3=m:AddTriangle(v2,v3,v4)
local faces=m:GetVertexFaces(v1)
assert(#faces==2 and faces[1]==f1 and faces[2]==f2)
faces[1]=0
assert(m:GetVertexFaces(v1)[1]==f1 and #m:GetVertexFaces(v5)==0)
local function same(face,x,y,z)
    local t=m:GetFaceVertices(face);assert(#t==3 and t[1]==x and t[2]==y and t[3]==z)
end
local vertices={v4,v2,v3}
m:SetFaceVertices(f1,vertices)
vertices[1]=0
same(f1,v4,v2,v3)
assert(#m:GetFaces()==3 and m:GetFaces()[1]==f1 and #m:GetVertices()==5)
assert(#m:GetVertexFaces(v1)==1 and m:GetVertexFaces(v1)[1]==f2)
assert(#m:GetVertexFaces(v4)==3)
assert(#m:GetAdjacentFaces(f1)==2)
m:SetFaceVertices(f1,{v3,v2,v4})
same(f1,v3,v2,v4)
local other=a:CreateEditableMesh()
local foreign=other:AddVertex(Vector3.new(1,1,1))
local other2=other:AddVertex(Vector3.new(2,1,1))
local other3=other:AddVertex(Vector3.new(1,2,1))
local foreignFace=other:AddTriangle(foreign,other2,other3)
bad(function() m:SetFaceVertices(f1,{v1,v2,v5}) end)
bad(function() m:SetFaceVertices(f1,{v1,v1,v3}) end)
bad(function() m:SetFaceVertices(f1,{v1,v2,foreign}) end)
bad(function() m:SetFaceVertices(f1,{v1,v2,f2}) end)
bad(function() m:SetFaceVertices(f1,{v1,v2}) end)
bad(function() m:SetFaceVertices(f1,{v1,v2,v3,v4}) end)
bad(function() m:SetFaceVertices(f1,{[1]=v1,[3]=v2,[4]=v3}) end)
bad(function() m:SetFaceVertices(f1,{v1,v2,v3,extra=true}) end)
bad(function() m:SetFaceVertices(foreignFace,{v1,v2,v3}) end)
bad(function() m:GetVertexFaces(f1) end)
bad(function() m:GetVertexFaces(foreign) end)
same(f1,v3,v2,v4)
assert(#m:GetFaces()==3 and #m:GetVertices()==5)
local fixed=a:CreateEditableMeshAsync(Content.fromObject(m))
local fv=fixed:GetVertices();local ff=fixed:GetFaces()
assert(fixed.FixedSize and #fixed:GetVertexFaces(fv[4])==3)
bad(function() fixed:SetFaceVertices(ff[1],{fv[1],fv[2],fv[3]}) end)
bad(function() fixed:BatchRemove({ff[1]}) end)
assert(#fixed:GetFaces()==3)
fixed:Destroy()
local copy=a:CreateEditableMeshAsync(Content.fromObject(m),{FixedSize=false})
local cv=copy:GetVertices();local cf=copy:GetFaces()
assert(#copy:GetVertexFaces(cv[4])==3)
copy:SetFaceVertices(cf[1],{cv[1],cv[2],cv[3]})
assert(copy:GetFaceVertices(cf[1])[1]==cv[1]);same(f1,v3,v2,v4)
copy:Destroy()
m:BatchRemove({})
assert(#m:GetFaces()==3)
bad(function() m:BatchRemove({f1,foreignFace}) end)
bad(function() m:BatchRemove({f1,v1}) end)
bad(function() m:BatchRemove({[1]=f1,[3]=f2}) end)
bad(function() m:BatchRemove({f1,f2,extra=true}) end)
assert(#m:GetFaces()==3 and #m:GetVertices()==5)
m:BatchRemove({f1,f2,f1})
assert(#m:GetFaces()==1 and m:GetFaces()[1]==f3 and #m:GetVertices()==5)
assert(#m:GetVertexFaces(v1)==0 and #m:GetVertexFaces(v2)==1 and m:GetVertexFaces(v2)[1]==f3)
bad(function() m:BatchRemove({f3,f1}) end)
assert(#m:GetFaces()==1 and m:GetFaces()[1]==f3)
local removed=m:RemoveUnused();assert(#removed==2)
bad(function() m:GetVertexFaces(v1) end)
bad(function() m:SetFaceVertices(f3,{v2,v3,v5}) end)
same(f3,v2,v3,v4)
m:BatchRemove({f3})
assert(#m:GetFaces()==0 and #m:GetVertices()==3)
assert(#m:RemoveUnused()==3 and #m:GetVertices()==0)
other:Destroy()
local fresh=game.AssetService:CreateEditableMesh()
local x=fresh:AddVertex(Vector3.zero);local y=fresh:AddVertex(Vector3.new(1,0,0));local z=fresh:AddVertex(Vector3.new(0,1,0))
local ids={}
for i=1,4096 do ids[i]=fresh:AddTriangle(x,y,z) end
local tooMany={};for i=1,8193 do tooMany[i]=ids[1] end
bad(function() fresh:BatchRemove(tooMany) end)
assert(#fresh:GetFaces()==4096)
fresh:BatchRemove(ids)
assert(#fresh:GetFaces()==0 and #fresh:GetVertices()==3)
assert(fresh:AddTriangle(x,y,z)~=ids[1])
local state=require(game.ReplicatedStorage.MeshTopologyState);state.mesh=fresh;state.vertex=x
m:Destroy()
bad(function() m:BatchRemove({}) end)
bad(function() m:GetVertexFaces(v2) end)
print("LOCAL_EDITABLE_MESH_TOPOLOGY_OK")
"""};
scene.Scripts.Add(lua);var logs=new List<string>();var runtime=new LuaXRuntime(scene,output:logs.Add);runtime.Run(lua.Id);
if(!logs.Contains("LOCAL_EDITABLE_MESH_TOPOLOGY_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
lua.Source="""
local state=require(game.ReplicatedStorage.MeshTopologyState)
assert(not pcall(function() state.mesh:GetVertexFaces(state.vertex) end))
assert(not pcall(function() state.mesh:BatchRemove({}) end))
print("LOCAL_EDITABLE_MESH_TOPOLOGY_RESET_OK")
""";
logs.Clear();runtime.RunAll();
if(!logs.Contains("LOCAL_EDITABLE_MESH_TOPOLOGY_RESET_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LOCAL_EDITABLE_MESH_TOPOLOGY_OK");Console.WriteLine("LOCAL_EDITABLE_MESH_TOPOLOGY_RESET_OK");

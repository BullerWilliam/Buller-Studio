using System.IO;
using System.Numerics;
using BullerStudio.Models;
using BullerStudio.Services;

var folder=Path.Combine(Path.GetTempPath(),"BullerEditableMeshCopy-"+Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(Path.Combine(folder,"assets"));
try
{
    const string obj="v 10 20 30\nv 12 20 30\nv 10 24 30\nv 10 20 36\nv 10 20 30\nv 20 30 40\nf 1 2 3\nf 5 3 4\nf -5 -4 -3\nf 1 2 3 4\n";
    var scene=new GameProject{ProjectPath=folder};
    var tooLarge=string.Concat(Enumerable.Range(1,4097).Select(i=>$"v {i} {i%2} 0\n"))+"f 1 2 3\n";
    foreach(var (name,content,registered) in new[]{("source shape.obj",obj,true),("bad.obj","v 0 0 0\nf 1 2 3\n",true),("unregistered.obj",obj,false),("large.obj",tooLarge,true)})
    {
        File.WriteAllText(Path.Combine(folder,"assets",name),content);
        if(registered)scene.Assets.Add(new ProjectAsset{Id=name,Name=name,RelativePath="assets/"+name});
    }
    var module=new SceneNode{Type="ModuleScript",Name="EditableMeshCopyState"};
    scene.ReplicatedStorage.Children.Add(module);
    scene.Scripts.Add(new GameScript{Id=module.Id,Name=module.Name,Source="return {}"});
    var lua=new GameScript{Source="""
local a=game:GetService("AssetService")
assert(type(a.CreateEditableMeshAsync)=="function","editable mesh snapshot factory missing")
local function bad(fn) assert(not pcall(fn)) end
local uri=Content.fromUri("rbxasset://assets/source%20shape.obj")
local m=a:CreateEditableMeshAsync(uri)
assert(typeof(m)=="EditableMesh" and m.FixedSize==true and m.Parent==nil)
local v=m:GetVertices();local f=m:GetFaces()
assert(#v==6 and #f==5 and v[1]~=v[5])
assert(m:GetPosition(v[1])==Vector3.new(10,20,30) and m:GetPosition(v[5])==m:GetPosition(v[1]))
assert(m:GetPosition(v[6])==Vector3.new(20,30,40))
assert(m:GetSize()==Vector3.new(10,10,10) and m:GetCenter()==Vector3.new(15,25,35))
local expected={{1,2,3},{5,3,4},{2,3,4},{1,2,3},{1,3,4}}
for i,face in ipairs(f) do local corners=m:GetFaceVertices(face);for j=1,3 do assert(corners[j]==v[expected[i][j]]) end end
bad(function() m:AddVertex(Vector3.zero) end)
bad(function() m:AddTriangle(v[1],v[2],v[3]) end)
bad(function() m:RemoveFace(f[1]) end)
bad(function() m:RemoveUnused() end)
bad(function() m:Clear() end)
bad(function() m:SetPosition(v[2],m:GetPosition(v[1])) end)
assert(#m:GetFaces()==5 and #m:GetVertices()==6)
m:SetPosition(v[2],Vector3.new(13,20,30))
local object=Content.fromObject(m)
assert(typeof(object)=="Content" and object.SourceType==Enum.ContentSourceType.Object and object.Object==m and object.Uri==nil)
assert(Content.fromObject(m)==object)
local copy=a:CreateEditableMeshAsync(object,{FixedSize=false})
assert(copy.FixedSize==false and #copy:GetVertices()==6 and #copy:GetFaces()==5)
local cv=copy:GetVertices();local cf=copy:GetFaces()
assert(cv[1]~=v[1] and cf[1]~=f[1] and copy:GetPosition(cv[2])==Vector3.new(13,20,30))
for i,face in ipairs(cf) do local corners=copy:GetFaceVertices(face);for j=1,3 do assert(corners[j]==cv[expected[i][j]]) end end
m:SetPosition(v[2],Vector3.new(14,20,30));assert(copy:GetPosition(cv[2])==Vector3.new(13,20,30))
copy:SetPosition(cv[2],Vector3.new(15,20,30));assert(m:GetPosition(v[2])==Vector3.new(14,20,30))
assert(#copy:RemoveUnused()==1 and #copy:GetVertices()==5)
copy:RemoveFace(cf[1]);assert(#copy:GetFaces()==4 and #m:GetFaces()==5)
local again=a:CreateEditableMeshAsync(uri,{FixedSize=false})
assert(again:GetPosition(again:GetVertices()[2])==Vector3.new(12,20,30))
again:Destroy()
local fixedCopy=a:CreateEditableMeshAsync(Content.fromObject(copy))
assert(fixedCopy.FixedSize and #fixedCopy:GetFaces()==4 and #fixedCopy:GetVertices()==5)
fixedCopy:Destroy()
m:Destroy()
bad(function() a:CreateEditableMeshAsync(object) end)
bad(function() Content.fromObject(m) end)
assert(copy:GetPosition(cv[2])==Vector3.new(15,20,30))
bad(function() a:CreateEditableMeshAsync(uri,{FixedSize="false"}) end)
bad(function() a:CreateEditableMeshAsync(uri,{Other=true}) end)
bad(function() a:CreateEditableMeshAsync(Content.none) end)
bad(function() a:CreateEditableMeshAsync(Content.fromAssetId(12345)) end)
bad(function() a:CreateEditableMeshAsync(Content.fromUri("https://example.invalid/mesh.obj")) end)
bad(function() a:CreateEditableMeshAsync(Content.fromUri("rbxasset://assets/../assets/source%20shape.obj")) end)
bad(function() a:CreateEditableMeshAsync(Content.fromUri("rbxasset://assets/bad.obj")) end)
bad(function() a:CreateEditableMeshAsync(Content.fromUri("rbxasset://assets/unregistered.obj")) end)
bad(function() a:CreateEditableMeshAsync(Content.fromUri("rbxasset://assets/large.obj")) end)
bad(function() a:CreateEditableMeshAsync({SourceType="Object",Object=copy}) end)
local img=a:CreateEditableImage({Size=Vector2.one})
bad(function() a:CreateEditableMeshAsync(Content.fromObject(img)) end)
bad(function() a:CreateEditableImageAsync(Content.fromObject(copy)) end)
bad(function() a:CreateMeshPartAsync(Content.fromObject(copy)) end)
img:Destroy();copy:Destroy()
local large=a:CreateEditableMesh()
for i=1,4096 do large:AddVertex(Vector3.new(i,0,0)) end
local largeContent=Content.fromObject(large)
local full=a:CreateEditableMeshAsync(largeContent)
assert(full and #full:GetVertices()==4096)
assert(a:CreateEditableMeshAsync(largeContent)==nil)
assert(#large:GetVertices()==4096 and #full:GetVertices()==4096)
full:Destroy()
local reclaimed=a:CreateEditableMeshAsync(largeContent,{FixedSize=false})
assert(reclaimed and #reclaimed:GetVertices()==4096)
reclaimed:Destroy();large:Destroy()
local state=require(game.ReplicatedStorage.EditableMeshCopyState)
state.mesh=a:CreateEditableMeshAsync(uri);state.content=Content.fromObject(state.mesh)
print("LOCAL_EDITABLE_MESH_COPY_OK")
"""};
    scene.Scripts.Add(lua);
    var logs=new List<string>();var runtime=new LuaXRuntime(scene,output:logs.Add);runtime.Run(lua.Id);
    if(!logs.Contains("LOCAL_EDITABLE_MESH_COPY_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
    if(File.ReadAllText(Path.Combine(folder,"assets","source shape.obj"))!=obj)throw new Exception("Source OBJ mutated.");
    var parsed=LocalObjMeshFactory.ReadRegistered(scene,"rbxasset://assets/source%20shape.obj");
    if(parsed.Size!=new Vector3(2,4,6)||parsed.Triangles.Length!=5||
       parsed.Triangles[0]!=new LocalObjMeshFactory.Triangle(new(-.5f,-.5f,-.5f),new(.5f,-.5f,-.5f),new(-.5f,.5f,-.5f)))
        throw new Exception("Existing normalized renderer geometry changed.");
    if(parsed.SourceVertices.Length!=6||parsed.SourceVertices[0]!=new Vector3(10,20,30)||parsed.SourceVertices[4]!=parsed.SourceVertices[0]||
       parsed.SourceVertices[5]!=new Vector3(20,30,40)||parsed.SourceTriangles[1]!=new LocalObjMeshFactory.IndexedTriangle(4,2,3)||
       parsed.SourceTriangles[2]!=new LocalObjMeshFactory.IndexedTriangle(1,2,3)||parsed.SourceTriangles[4]!=new LocalObjMeshFactory.IndexedTriangle(0,2,3))
        throw new Exception("OBJ original indexed topology changed.");
    lua.Source="""
local a=game.AssetService
local state=require(game.ReplicatedStorage.EditableMeshCopyState)
assert(not pcall(function() a:CreateEditableMeshAsync(state.content) end))
assert(not pcall(function() state.mesh:GetVertices() end))
assert(a:CreateEditableMeshAsync(Content.fromUri("rbxasset://assets/source%20shape.obj")))
print("LOCAL_EDITABLE_MESH_COPY_RESET_OK")
""";
    logs.Clear();runtime.RunAll();
    if(!logs.Contains("LOCAL_EDITABLE_MESH_COPY_RESET_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
    Console.WriteLine("LOCAL_EDITABLE_MESH_COPY_OK");Console.WriteLine("LOCAL_EDITABLE_MESH_COPY_RESET_OK");
}
finally{Directory.Delete(folder,true);}

using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
var module=new SceneNode{Type="ModuleScript",Name="OpaqueMeshState"};
scene.ReplicatedStorage.Children.Add(module);
scene.Scripts.Add(new GameScript{Id=module.Id,Name=module.Name,Source="return {}"});
var lua=new GameScript{Source="""
local a=game.AssetService
local m=a:CreateEditableMesh()
local v1=m:AddVertex(Vector3.new(0,0,0))
local v2=m:AddVertex(Vector3.new(4,0,0))
local v3=m:AddVertex(Vector3.new(0,4,0))
local v4=m:AddVertex(Vector3.new(0,0,3))
local duplicate=m:AddVertex(Vector3.zero)
local unused=m:AddVertex(Vector3.new(9,8,7))
local f1=m:AddTriangle(v1,v2,v3)
local f2=m:AddTriangle(duplicate,v3,v4)
local source=Content.fromObject(m)
local code,opaque=a:CreateDataModelContentAsync(source,{})
assert(code==Enum.CreateContentResult.Success and typeof(opaque)=="Content","opaque mesh snapshot missing")
assert(opaque.SourceType==Enum.ContentSourceType.Opaque and opaque.Object==nil and opaque.Uri==nil)
local function bad(fn) assert(not pcall(fn)) end
bad(function() opaque.Object=m end)
bad(function() rawset(opaque,"Uri","fake") end)
bad(function() a:CreateDataModelContentAsync(opaque) end)
bad(function() a:CreateDataModelContentAsync(Content.none) end)
bad(function() a:CreateDataModelContentAsync({SourceType="Object",Object=m}) end)
bad(function() a:CreateDataModelContentAsync(source,{Unknown=true}) end)
m:SetPosition(v2,Vector3.new(5,0,0))
m:RemoveFace(f1);m:RemoveUnused()
local nextCode,second=a:CreateDataModelContentAsync(source)
assert(nextCode==Enum.CreateContentResult.Success and second~=opaque)
m:Destroy()
bad(function() a:CreateDataModelContentAsync(source) end)
local first=a:CreateEditableMeshAsync(opaque)
local other=a:CreateEditableMeshAsync(opaque,{FixedSize=false})
local changed=a:CreateEditableMeshAsync(second)
local function verify(mesh)
    local v=mesh:GetVertices();local f=mesh:GetFaces()
    assert(#v==6 and #f==2 and v[1]~=v[5])
    assert(mesh:GetPosition(v[1])==Vector3.zero and mesh:GetPosition(v[5])==Vector3.zero)
    assert(mesh:GetPosition(v[2])==Vector3.new(4,0,0) and mesh:GetPosition(v[6])==Vector3.new(9,8,7))
    local x=mesh:GetFaceVertices(f[1]);assert(x[1]==v[1] and x[2]==v[2] and x[3]==v[3])
    local y=mesh:GetFaceVertices(f[2]);assert(y[1]==v[5] and y[2]==v[3] and y[3]==v[4])
    return v,f
end
local fv,ff=verify(first);local ov,of=verify(other)
assert(first.FixedSize and not other.FixedSize and fv[1]~=ov[1] and ff[1]~=of[1])
assert(#changed:GetVertices()==3 and #changed:GetFaces()==1)
first:SetPosition(fv[2],Vector3.new(6,0,0))
other:RemoveFace(of[1]);other:RemoveUnused()
local fresh=a:CreateEditableMeshAsync(opaque);verify(fresh)
assert(#fresh:GetVertices()==6 and fresh:GetPosition(fresh:GetVertices()[2])==Vector3.new(4,0,0))
local againCode,again=a:CreateDataModelContentAsync(Content.fromObject(fresh))
assert(againCode==Enum.CreateContentResult.Success and again~=opaque)
first:Destroy();other:Destroy();changed:Destroy();fresh:Destroy()
local image=a:CreateEditableImage({Size=Vector2.one})
local imageCode,imageOpaque=a:CreateDataModelContentAsync(Content.fromObject(image))
assert(imageCode==Enum.CreateContentResult.Success)
bad(function() a:CreateEditableMeshAsync(imageOpaque) end)
bad(function() a:CreateEditableImageAsync(opaque) end)
bad(function() a:CreateMeshPartAsync(opaque) end)
image:Destroy()
local large=a:CreateEditableMesh()
for i=1,4096 do large:AddVertex(Vector3.new(i,0,0)) end
local object=Content.fromObject(large)
local snapshots={}
for i=1,7 do
    local status,value=a:CreateDataModelContentAsync(object)
    assert(status==Enum.CreateContentResult.Success and value.SourceType==Enum.ContentSourceType.Opaque)
    snapshots[i]=value
end
local exhausted,empty=a:CreateDataModelContentAsync(object)
assert(exhausted==Enum.CreateContentResult.StorageLimitExceeded and empty==Content.none)
local filled=a:CreateEditableMeshAsync(snapshots[1])
assert(filled and #filled:GetVertices()==4096)
assert(a:CreateEditableMeshAsync(snapshots[2])==nil)
large:Destroy()
local reopened=a:CreateEditableMeshAsync(snapshots[2],{FixedSize=false})
assert(reopened and #reopened:GetVertices()==4096)
filled:Destroy();reopened:Destroy()
local last=a:CreateEditableMeshAsync(snapshots[7]);assert(last and #last:GetVertices()==4096);last:Destroy()
local tiny=a:CreateEditableImage({Size=Vector2.one})
assert(a:CreateDataModelContentAsync(Content.fromObject(tiny))==Enum.CreateContentResult.Success)
tiny:Destroy()
require(game.ReplicatedStorage.OpaqueMeshState).content=opaque
print("LOCAL_OPAQUE_MESH_CONTENT_OK")
"""};
scene.Scripts.Add(lua);var logs=new List<string>();var runtime=new LuaXRuntime(scene,output:logs.Add);runtime.Run(lua.Id);
if(!logs.Contains("LOCAL_OPAQUE_MESH_CONTENT_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
lua.Source="""
local a=game.AssetService
local previous=require(game.ReplicatedStorage.OpaqueMeshState).content
assert(previous.SourceType==Enum.ContentSourceType.Opaque)
assert(not pcall(function() a:CreateEditableMeshAsync(previous) end))
local m=a:CreateEditableMesh()
for i=1,4096 do m:AddVertex(Vector3.new(i,0,0)) end
local object=Content.fromObject(m)
for i=1,8 do local code,value=a:CreateDataModelContentAsync(object);assert(code==Enum.CreateContentResult.Success and value.SourceType==Enum.ContentSourceType.Opaque) end
local exhausted,empty=a:CreateDataModelContentAsync(object)
assert(exhausted==Enum.CreateContentResult.StorageLimitExceeded and empty==Content.none)
m:Destroy()
print("LOCAL_OPAQUE_MESH_RESET_OK")
""";
logs.Clear();runtime.RunAll();
if(!logs.Contains("LOCAL_OPAQUE_MESH_RESET_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
lua.Source="""
local a=game.AssetService
local m=a:CreateEditableMesh();local object=Content.fromObject(m)
local contents={}
for i=1,128 do local code,value=a:CreateDataModelContentAsync(object);assert(code==Enum.CreateContentResult.Success);contents[i]=value end
local code,value=a:CreateDataModelContentAsync(object)
assert(code==Enum.CreateContentResult.StorageLimitExceeded and value==Content.none)
local held={m}
for i=2,32 do held[i]=a:CreateEditableMeshAsync(contents[i]);assert(held[i] and #held[i]:GetVertices()==0) end
assert(a:CreateEditableMeshAsync(contents[1])==nil)
held[1]:Destroy();held[1]=a:CreateEditableMeshAsync(contents[1]);assert(held[1])
for _,mesh in ipairs(held) do mesh:Destroy() end
print("LOCAL_OPAQUE_MESH_ITEM_LIMIT_OK")
""";
logs.Clear();runtime.RunAll();
if(!logs.Contains("LOCAL_OPAQUE_MESH_ITEM_LIMIT_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LOCAL_OPAQUE_MESH_CONTENT_OK");Console.WriteLine("LOCAL_OPAQUE_MESH_RESET_OK");Console.WriteLine("LOCAL_OPAQUE_MESH_ITEM_LIMIT_OK");

using System.IO;
using System.Text.Json;
using System.Numerics;
using BullerStudio.Models;
using BullerStudio.Services;

var folder=Path.Combine(Path.GetTempPath(),"BullerObjFactory-"+Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(Path.Combine(folder,"assets"));
try
{
    var obj="v 10 20 30\nv 12 20 30\nv 10 24 30\nv 10 20 36\nf 1 2 3\nf 1 2 4\nf 1 3 4\nf -3 -2 -1\n";
    var scene=new GameProject{ProjectPath=folder};
    foreach(var (name,content,registered) in new[]{("shape mesh.obj",obj,true),("bad.obj","v 0 0 0\nf 1 2 3\n",true),("unregistered.obj",obj,false)})
    {
        File.WriteAllText(Path.Combine(folder,"assets",name),content);
        if(registered)scene.Assets.Add(new ProjectAsset{Id=name,Name=name,RelativePath="assets/"+name});
    }
    var lua=new GameScript{Source="""
local a=game:GetService("AssetService")
assert(type(a.CreateMeshPartAsync)=="function","local mesh factory missing")
local content=Content.fromUri("rbxasset://assets/shape%20mesh.obj")
local mesh=a:CreateMeshPartAsync(content,{CollisionFidelity=Enum.CollisionFidelity.Box,RenderFidelity=Enum.RenderFidelity.Precise})
assert(mesh:IsA("MeshPart") and mesh.Parent==nil)
assert(mesh.MeshSize==Vector3.new(2,4,6) and mesh.Size==mesh.MeshSize)
assert(typeof(mesh.MeshContent)=="Content" and mesh.MeshContent.Uri==content.Uri)
assert(mesh.MeshId==content.Uri and mesh.CollisionFidelity==Enum.CollisionFidelity.Box and mesh.RenderFidelity==Enum.RenderFidelity.Precise)
local function bad(fn) assert(not pcall(fn)) end
bad(function() mesh.MeshContent=Content.none end)
bad(function() mesh.MeshId="bad.obj" end)
bad(function() mesh.MeshSize=Vector3.one end)
bad(function() mesh:SetProperty("Asset","bad.obj") end)
bad(function() mesh.CollisionFidelity=Enum.CollisionFidelity.Hull end)
mesh.Size=Vector3.new(4,8,12);mesh.Position=Vector3.new(0,20,0)
mesh.Name="FactoryMesh";mesh.Parent=workspace
assert(mesh.Size==Vector3.new(4,8,12) and mesh.MeshSize==Vector3.new(2,4,6))
local copy=mesh:Clone()
assert(copy.Parent==nil and copy.MeshContent.Uri==content.Uri and copy.MeshSize==mesh.MeshSize)
bad(function() copy.MeshId="bad.obj" end)
copy:Destroy()
local hit=workspace:Raycast(Vector3.new(0,30,0),Vector3.new(0,-20,0))
assert(hit and hit.Instance==mesh and math.abs(hit.Position.Y-24)<.01)
local default=a:CreateMeshPartAsync(content)
assert(default.CollisionFidelity==Enum.CollisionFidelity.Box and default.RenderFidelity==Enum.RenderFidelity.Automatic)
default:Destroy()
bad(function() a:CreateMeshPartAsync(Content.fromAssetId(123)) end)
bad(function() a:CreateMeshPartAsync(Content.fromUri("https://example.invalid/shape.obj")) end)
bad(function() a:CreateMeshPartAsync(Content.fromUri("rbxasset://assets/unregistered.obj")) end)
bad(function() a:CreateMeshPartAsync(Content.fromUri("rbxasset://assets/bad.obj")) end)
bad(function() a:CreateMeshPartAsync(Content.fromUri("rbxasset://assets/../assets/shape%20mesh.obj")) end)
bad(function() a:CreateMeshPartAsync(content,{CollisionFidelity=Enum.CollisionFidelity.Hull}) end)
bad(function() a:CreateMeshPartAsync(content,{RenderFidelity=Enum.RenderFidelity.Performance}) end)
bad(function() a:CreateMeshPartAsync(content,{FluidFidelity=Enum.FluidFidelity.UsePreciseGeometry}) end)
bad(function() a:CreateMeshPartAsync(content,{Unknown=true}) end)
local ordinary=Instance.new("MeshPart")
ordinary.MeshId="assets/bad.obj"
assert(ordinary.MeshId=="assets/bad.obj")
ordinary:Destroy()
print("LOCAL_OBJ_FACTORY_OK")
"""};
    scene.Scripts.Add(lua);
    var logs=new List<string>();
    var runtime=new LuaXRuntime(scene,output:logs.Add);runtime.Run(lua.Id);
    if(!logs.Contains("LOCAL_OBJ_FACTORY_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
    var parsed=LocalObjMeshFactory.ReadRegistered(scene,"rbxasset://assets/shape%20mesh.obj");
    if(parsed.Size!=new Vector3(2,4,6)||parsed.Triangles.Length!=4||
       parsed.Triangles[0]!=new LocalObjMeshFactory.Triangle(new(-.5f,-.5f,-.5f),new(.5f,-.5f,-.5f),new(-.5f,.5f,-.5f))||
       parsed.Triangles[3]!=new LocalObjMeshFactory.Triangle(new(.5f,-.5f,-.5f),new(-.5f,.5f,-.5f),new(-.5f,-.5f,.5f)))
        throw new Exception("Factory renderer geometry normalization or face order incorrect.");
    var part=scene.Workspace.Children.Single(n=>n.Name=="FactoryMesh");
    if(!part.Size.SequenceEqual(new float[]{4,8,12})||File.ReadAllText(GameProjectStore.GetSafeAssetFilePathInAssets(scene,part.Asset))!=obj)
        throw new Exception("Factory mesh data or renderer path failed.");
    var asset=scene.Assets.Single(a=>a.Name=="shape mesh.obj");
    GameProjectStore.MoveAssetAsync(scene,asset,"Moved").GetAwaiter().GetResult();
    if(File.ReadAllText(GameProjectStore.GetSafeAssetFilePathInAssets(scene,part.Asset))!=obj)throw new Exception("Moved asset lost mesh path.");
    var restored=JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(scene,GameProjectStore.JsonOptions),GameProjectStore.JsonOptions)!;
    restored.ProjectPath=folder;GameProjectStore.EnsureProject(restored);restored.Scripts.Clear();
    var verify=new GameScript{Source="""
local m=workspace.FactoryMesh
assert(m.MeshSize==Vector3.new(2,4,6) and m.Size==Vector3.new(4,8,12))
assert(m.MeshContent.Uri=="rbxasset://assets/Moved/shape%20mesh.obj")
assert(not pcall(function() m.MeshId="bad.obj" end))
print("LOCAL_OBJ_FACTORY_RELOAD_OK")
"""};
    restored.Scripts.Add(verify);new LuaXRuntime(restored,output:logs.Add).Run(verify.Id);
    if(!logs.Contains("LOCAL_OBJ_FACTORY_RELOAD_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
    Console.WriteLine("LOCAL_OBJ_FACTORY_OK");
}
finally{Directory.Delete(folder,true);}

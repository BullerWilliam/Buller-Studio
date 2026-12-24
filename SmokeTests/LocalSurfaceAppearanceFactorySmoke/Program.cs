using System.IO;
using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var folder=Path.Combine(Path.GetTempPath(),"BullerSurfaceFactory-"+Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(Path.Combine(folder,"assets"));
try
{
    var pixels=Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAIAAACQd1PeAAAABklEQVR4nGPgUbLFz2qFAAAABklEQVQAAACkAGc9URiHAAAAAElFTkSuQmCC");
    var scene=new GameProject{ProjectPath=folder};
    foreach(var name in new[]{"color map.png","normal.png","metal.png","rough.png","emissive.png"})
    {
        File.WriteAllBytes(Path.Combine(folder,"assets",name),pixels);
        scene.Assets.Add(new ProjectAsset{Id=name,Name=name,RelativePath="assets/"+name,Size=pixels.Length});
    }
    File.WriteAllBytes(Path.Combine(folder,"assets","unregistered.png"),pixels);
    File.WriteAllBytes(Path.Combine(folder,"assets","damaged.png"),pixels[..^2]);
    scene.Assets.Add(new ProjectAsset{Id="damaged",Name="damaged.png",RelativePath="assets/damaged.png",Size=pixels.Length-2});
    var author=new GameScript{Source="""
local assets=game:GetService("AssetService")
assert(type(assets.CreateSurfaceAppearanceAsync)=="function","surface factory missing")
local uri=Content.fromUri("rbxasset://assets/color%20map.png")
local normal=Content.fromUri("rbxasset://assets/normal.png")
local metal=Content.fromUri("rbxasset://assets/metal.png")
local rough=Content.fromUri("rbxasset://assets/rough.png")
local emissive=Content.fromUri("rbxasset://assets/emissive.png")
local maps={ColorMap=uri,NormalMap=normal,MetalnessMap=metal,RoughnessMap=rough,EmissiveMask=emissive}
local surface=assets:CreateSurfaceAppearanceAsync(maps)
assert(surface:IsA("SurfaceAppearance") and surface.Parent==nil)
assert(typeof(surface.ColorMapContent)=="Content" and surface.ColorMapContent.Uri==uri.Uri)
assert(surface.NormalMapContent.Uri==normal.Uri and surface.MetalnessMapContent.Uri==metal.Uri)
assert(surface.RoughnessMapContent.Uri==rough.Uri and surface.EmissiveMaskContent.Uri==emissive.Uri)
assert(surface:GetProperty("ColorMapContent").Uri==uri.Uri)
maps.ColorMap=normal
assert(surface.ColorMapContent.Uri==uri.Uri)
local function bad(fn) assert(not pcall(fn)) end
bad(function() surface.ColorMapContent=normal end)
bad(function() surface.ColorMap="assets/normal.png" end)
bad(function() surface:SetProperty("NormalMap","assets/metal.png") end)
bad(function() surface:SetProperty("EmissiveMaskContent",normal) end)
surface.Color=Color3.fromRGB(0,255,0)
surface.EmissiveStrength=2
local mesh=Instance.new("MeshPart",workspace)
mesh.Name="FactoryMesh"
surface.Name="FactorySurface";surface.Parent=mesh
assert(surface.Parent==mesh and surface.Color.G==1 and surface.EmissiveStrength==2)
local clone=surface:Clone()
assert(clone.Parent==nil and clone.ColorMapContent.Uri==uri.Uri)
bad(function() clone.ColorMap=normal.Uri end)
clone:Destroy()
local empty=assets:CreateSurfaceAppearanceAsync({})
assert(empty.ColorMapContent.SourceType==Enum.ContentSourceType.None)
empty:Destroy()
bad(function() assets:CreateSurfaceAppearanceAsync({Unknown=uri}) end)
bad(function() assets:CreateSurfaceAppearanceAsync({ColorMap="rbxasset://assets/normal.png"}) end)
bad(function() assets:CreateSurfaceAppearanceAsync({ColorMap=Content.fromUri("https://example.invalid/x.png")}) end)
bad(function() assets:CreateSurfaceAppearanceAsync({ColorMap=Content.fromAssetId(123)}) end)
bad(function() assets:CreateSurfaceAppearanceAsync({ColorMap=Content.fromUri("rbxasset://assets/unregistered.png")}) end)
bad(function() assets:CreateSurfaceAppearanceAsync({ColorMap=Content.fromUri("rbxasset://assets/damaged.png")}) end)
bad(function() assets:CreateSurfaceAppearanceAsync({ColorMap=Content.fromUri("rbxasset://assets/../assets/normal.png")}) end)
local image=assets:CreateEditableImage({Size=Vector2.one})
bad(function() assets:CreateSurfaceAppearanceAsync({ColorMap=Content.fromObject(image)}) end)
image:Destroy()
local ordinary=Instance.new("SurfaceAppearance")
ordinary.ColorMap="assets/normal.png"
assert(ordinary.ColorMap=="assets/normal.png")
ordinary:Destroy()
print("LOCAL_SURFACE_FACTORY_OK")
"""};
    scene.Scripts.Add(author);
    var logs=new List<string>();
    var runtime=new LuaXRuntime(scene,output:logs.Add);
    runtime.Run(author.Id);
    if(!logs.Contains("LOCAL_SURFACE_FACTORY_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
    var surface=scene.Workspace.Children.Single(n=>n.Name=="FactoryMesh").Children.Single(n=>n.Name=="FactorySurface");
    var maps=new[]{surface.SurfaceAppearanceColorMap,surface.SurfaceAppearanceNormalMap,surface.SurfaceAppearanceMetalnessMap,surface.SurfaceAppearanceRoughnessMap,surface.SurfaceAppearanceEmissiveMask};
    if(maps.Any(path=>!File.ReadAllBytes(GameProjectStore.GetSafeAssetFilePathInAssets(scene,path)).SequenceEqual(pixels)))
        throw new Exception("Factory did not store renderer-readable registered map paths.");
    var target=scene.Assets.Single(a=>a.Name=="color map.png");
    GameProjectStore.MoveAssetAsync(scene,target,"Moved").GetAwaiter().GetResult();
    if(surface.SurfaceAppearanceColorMap!="Moved/color map.png"||!File.ReadAllBytes(GameProjectStore.GetSafeAssetFilePathInAssets(scene,surface.SurfaceAppearanceColorMap)).SequenceEqual(pixels))
        throw new Exception("Factory map did not survive registered asset move.");
    var json=JsonSerializer.Serialize(scene,GameProjectStore.JsonOptions);
    var restored=JsonSerializer.Deserialize<GameProject>(json,GameProjectStore.JsonOptions)!;restored.ProjectPath=folder;
    GameProjectStore.EnsureProject(restored);restored.Scripts.Clear();
    var lua=new GameScript{Source="""
local surface=workspace.FactoryMesh.FactorySurface
assert(surface.ColorMapContent.Uri=="rbxasset://assets/Moved/color%20map.png" and surface.EmissiveMaskContent.Uri=="rbxasset://assets/emissive.png")
assert(not pcall(function() surface.ColorMap="assets/normal.png" end))
print("LOCAL_SURFACE_FACTORY_RELOAD_OK")
"""};
    restored.Scripts.Add(lua);
    var runtime2=new LuaXRuntime(restored,output:logs.Add);runtime2.Run(lua.Id);
    if(!logs.Contains("LOCAL_SURFACE_FACTORY_RELOAD_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
    Console.WriteLine("LOCAL_SURFACE_FACTORY_OK");
}
finally{Directory.Delete(folder,true);}

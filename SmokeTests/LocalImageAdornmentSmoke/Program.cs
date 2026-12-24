using System.IO;
using System.Numerics;
using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
Run(scene,"""
    local m=Instance.new("Model",workspace); m.Name="ImageHolder"
    local p=Instance.new("Part",m); p.Name="Target"
    local a=Instance.new("ImageHandleAdornment",m); assert(a,"create image adornment"); a.Name="ImageAdornment"
    assert(a:IsA("HandleAdornment") and a.Image=="rbxasset://textures/SurfacesDefault.png","inheritance/default asset")
    a.Adornee=p; a.Size=Vector2.new(3,5); a.DoubleSided=true; a.Transparency=.25; a.Color3=Color3.new(.25,.5,.75)
    a.ImageContent=Content.fromAssetId(12345)
    assert(a.Size==Vector2.new(3,5) and a.DoubleSided and a.Image=="rbxassetid://12345" and a.ImageContent==Content.fromAssetId(12345),"typed fields")
    local imageChanges=0; local contentChanges=0
    a:GetPropertyChangedSignal("Image"):Connect(function() imageChanges=imageChanges+1 end)
    a:GetPropertyChangedSignal("ImageContent"):Connect(function() contentChanges=contentChanges+1 end)
    a.Image="assets/sample.png"; a.Image="rbxasset://assets/sample.png"
    assert(a.Image=="rbxasset://assets/sample.png" and a.ImageContent.Uri==a.Image and imageChanges==1 and contentChanges==1,"alias and dedupe")
    assert(not pcall(function() a.Size=Vector3.new(1,2,3) end) and not pcall(function() a.Size=Vector2.new(-1,1) end) and not pcall(function() a.Image="assets/../escape.png" end),"typed rejects")
    local c=m:Clone(); c.Name="ImageCopy"; c:SetProperty("Parent",workspace)
    assert(c.ImageAdornment.Adornee==c.Target,"clone remap")
    c.ImageAdornment.ImageContent=Content.none
    c.ImageAdornment.Size=Vector2.new(1,2)
    assert(a.Image=="rbxasset://assets/sample.png" and a.Size==Vector2.new(3,5) and c.ImageAdornment.Image=="" and c.ImageAdornment.ImageContent==Content.none,"clone independent")
    c.Target:Destroy(); assert(c.ImageAdornment.Adornee==nil,"cleanup")
    print("LOCAL_IMAGE_ADORNMENT_OK")
    ""","LOCAL_IMAGE_ADORNMENT_OK");
var restored=JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(scene,GameProjectStore.JsonOptions),GameProjectStore.JsonOptions)!;
GameProjectStore.EnsureProject(restored);
Run(restored,"""
    local m=workspace.ImageHolder; local a=m.ImageAdornment
    assert(a.Adornee==m.Target and a.Size==Vector2.new(3,5) and a.Image=="rbxasset://assets/sample.png" and a.DoubleSided and a.Transparency==.25,"reload")
    assert(workspace.ImageCopy.ImageAdornment.ImageContent==Content.none and workspace.ImageCopy.ImageAdornment.Adornee==nil,"copy reload")
    print("LOCAL_IMAGE_ADORNMENT_RELOAD_OK")
    ""","LOCAL_IMAGE_ADORNMENT_RELOAD_OK");
var target=new SceneNode { Type="Part", Position=[1,2,3], Size=[2,2,2] };
var a=new SceneNode { Type="ImageHandleAdornment", Adornee=target.Id, Asset="assets/sample.png", LocalHandleAdornment=new() { ImageSize=[3,5], DoubleSided=true, Transparency=.25f } };
if(!LocalHandleAdornmentGeometry.TryCreate(a,target,out var preview) || preview.ImageAsset!="assets/sample.png" || preview.ImageSize is not {Length:2} size || !size.SequenceEqual(new float[]{3,5}) || !preview.ImageDoubleSided || preview.Opacity!=.75f || preview.WorldFrame[1]!=2)
    throw new Exception("Image geometry metadata mismatch.");
a.Asset="rbxassetid://12345";
if(LocalHandleAdornmentGeometry.TryCreate(a,target,out _))throw new Exception("External content must not preview.");
a.Asset="rbxasset://assets/../escape.png";
if(LocalHandleAdornmentGeometry.TryCreate(a,target,out _))throw new Exception("Traversal must not preview.");
if(EditorAssetAssignment.ResolveProperty("ImageHandleAdornment","png")!="Image" || EditorAssetAssignment.ResolveProperty("ImageHandleAdornment","mp3") is not null)
    throw new Exception("Image asset assignment mismatch.");
Console.WriteLine("LOCAL_IMAGE_ADORNMENT_GEOMETRY_OK");
var folder=Path.Combine(Path.GetTempPath(),"buller-image-adornment-"+Guid.NewGuid().ToString("N"));
try
{
    restored.ProjectPath=folder;
    Directory.CreateDirectory(Path.Combine(folder,"assets"));
    var originalFile=Path.Combine(folder,"assets","sample.png");
    byte[] bytes=[1,2,3,4];File.WriteAllBytes(originalFile,bytes);
    var asset=new ProjectAsset { Name="sample.png", RelativePath="assets/sample.png", Type="png" };
    restored.Assets.Add(asset);
    var image=GameProjectStore.Flatten(restored).Single(n=>n.Name=="ImageHolder").Children.Single(n=>n.Name=="ImageAdornment");
    await GameProjectStore.MoveAssetAsync(restored,asset,"Moved");
    var local=LocalImageAdornmentAsset.LocalPath(image.Asset);
    if(local!="assets/Moved/sample.png" || LocalImageAdornmentAsset.UriValue(image.Asset)!="rbxasset://assets/Moved/sample.png" ||
        !File.ReadAllBytes(GameProjectStore.GetSafeAssetFilePathInAssets(restored,local)).SequenceEqual(bytes) || File.Exists(originalFile))
        throw new Exception("Image asset move did not retain the local reference or bytes.");
    Console.WriteLine("LOCAL_IMAGE_ADORNMENT_ASSET_MOVE_OK");
}
finally {if(Directory.Exists(folder))Directory.Delete(folder,true);}
static void Run(GameProject scene,string source,string sentinel)
{
    scene.Scripts.Clear();
    var script=new GameScript { Source=source };
    scene.Scripts.Add(script);
    var logs=new List<string>();
    new LuaXRuntime(scene, output: logs.Add).Run(script.Id);
    if (!logs.SequenceEqual([sentinel,$"{script.Name} finished."])) throw new Exception(string.Join(Environment.NewLine,logs));
    Console.WriteLine(sentinel);
}

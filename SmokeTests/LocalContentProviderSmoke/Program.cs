using System.IO;
using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
var lua=new GameScript {Source="""
    local c=game:GetService("ContentProvider")
    assert(c==game.ContentProvider and c==game:FindService("ContentProvider"))
    assert(c:GetAssetFetchStatus("missing")==Enum.AssetFetchStatus.None)
    print("LOCAL_CONTENT_PROVIDER_OK")
    """};
scene.Scripts.Add(lua);
var logs=new List<string>();
var runtime=new LuaXRuntime(scene, output: logs.Add);
runtime.Run(lua.Id);
if (!logs.SequenceEqual(["LOCAL_CONTENT_PROVIDER_OK",$"{lua.Name} finished."])) throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LOCAL_CONTENT_PROVIDER_OK");

var directory=Path.Combine(Path.GetTempPath(),"BullerContent-"+Guid.NewGuid().ToString("N"));
var assets=Path.Combine(directory,"assets");
Directory.CreateDirectory(assets);
var path=Path.Combine(assets,"sample.png");
var other=Path.Combine(assets,"other.bin");
var px=Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+jRaoAAAAASUVORK5CYII=");
try
{
    File.WriteAllBytes(path,px);
    File.WriteAllBytes(other,[1,2,3]);
    File.WriteAllText(Path.Combine(directory,"outside.bin"),"outside project assets");
    using(var oversized=File.Create(Path.Combine(assets,"oversized.bin"))) oversized.SetLength(16*1024*1024+1);
    scene.ProjectPath=directory;
    scene.Assets=[
        new ProjectAsset {Name="sample.png",RelativePath="assets/sample.png"},
        new ProjectAsset {Name="other.bin",RelativePath="assets/other.bin"},
        new ProjectAsset {Name="missing.bin",RelativePath="assets/missing.bin"},
        new ProjectAsset {Name="escape.bin",RelativePath="../outside.bin"},
        new ProjectAsset {Name="oversized.bin",RelativePath="assets/oversized.bin"}
    ];
    var linked=false;
    try
    {
        File.CreateSymbolicLink(Path.Combine(assets,"link.bin"),Path.Combine(directory,"outside.bin"));
        scene.Assets.Add(new ProjectAsset {Name="link.bin",RelativePath="assets/link.bin"});
        linked=true;
    }
    catch(Exception ex) when (ex is IOException or UnauthorizedAccessException or PlatformNotSupportedException) {}
    logs.Clear();
    runtime=new LuaXRuntime(scene, output: logs.Add);
    void Run(string source,string sentinel)
    {
        logs.Clear();
        lua.Source=source;
        runtime.Run(lua.Id);
        if (!logs.SequenceEqual([sentinel,$"{lua.Name} finished."])) throw new Exception(string.Join(Environment.NewLine,logs));
    }
    Run("""
        local c=game:GetService("ContentProvider")
        assert(c:IsA("ContentProvider") and c:IsA("Instance"))
        local status=Enum.AssetFetchStatus
        local image=Instance.new("ImageLabel",game.StarterGui.ScreenGui)
        image.Image="sample.png"
        local list={image,"assets/other.bin","missing.bin","escape.bin","oversized.bin","rbxassetid://12345"}
        local expected={"sample.png","assets/other.bin","missing.bin","escape.bin","oversized.bin","rbxassetid://12345"}
        local received={}
        c:PreloadAsync(list,function(reference,result)
            table.insert(received,reference)
            local index=#received
            assert(reference==expected[index],reference)
            assert(result==(index<=2 and status.Success or status.Failure),result)
            assert(c:GetAssetFetchStatus(reference)==result)
            list[2]="tampered"
        end)
        assert(#received==6)
        assert(c:GetAssetFetchStatus("assets/sample.png")==status.Success)
        assert(c:GetAssetFetchStatus(GetAssetPath("sample.png"))==status.Success)
        assert(c:GetAssetFetchStatus("other.bin")==status.Success)
        assert(c:GetAssetFetchStatus("not-requested")==status.None)
        assert(not pcall(function() c:PreloadAsync({[2]="sample.png"}) end))
        assert(not pcall(function() c:PreloadAsync({"sample.png",false}) end))
        assert(not pcall(function() c:PreloadAsync({"sample.png"},true) end))
        c:PreloadAsync({"sample.png"})
        print("LOCAL_CONTENT_FILE_CACHE_OK")
        ""","LOCAL_CONTENT_FILE_CACHE_OK");
    using(var stream=LocalContentAssetCache.OpenCached(scene,path))
    {
        if(stream is null || stream.CanWrite) throw new Exception("No read-only GUI asset cache stream");
        using var buffer=new MemoryStream();
        stream.CopyTo(buffer);
        if(!buffer.ToArray().SequenceEqual(px)) throw new Exception("Preload did not retain original image bytes");
    }
    if(LocalContentAssetCache.OpenCached(new GameProject { ProjectPath=directory },path) is not null)
        throw new Exception("Project cache leaked across projects");
    if(linked) Run("""
        local c=game.ContentProvider
        c:PreloadAsync({"link.bin"})
        assert(c:GetAssetFetchStatus("link.bin")==Enum.AssetFetchStatus.Failure)
        print("LOCAL_CONTENT_SYMLINK_OK")
        ""","LOCAL_CONTENT_SYMLINK_OK");
    File.WriteAllBytes(path,[4,5,6,7]);
    if(LocalContentAssetCache.OpenCached(scene,path) is not null) throw new Exception("Changed asset had stale cached bytes");
    Run("""
        local c=game.ContentProvider
        assert(c:GetAssetFetchStatus("sample.png")==Enum.AssetFetchStatus.None)
        c:PreloadAsync({"sample.png"})
        assert(c:GetAssetFetchStatus("sample.png")==Enum.AssetFetchStatus.Success)
        print("LOCAL_CONTENT_INVALIDATION_OK")
        ""","LOCAL_CONTENT_INVALIDATION_OK");
    using(var updated=LocalContentAssetCache.OpenCached(scene,path))
    {
        if(updated is null || updated.ReadByte()!=4) throw new Exception("Changed asset was not reloaded");
    }
    Console.WriteLine("LOCAL_CONTENT_FILE_CACHE_OK");
    if(linked) Console.WriteLine("LOCAL_CONTENT_SYMLINK_OK");
    Console.WriteLine("LOCAL_CONTENT_INVALIDATION_OK");
}
finally { Directory.Delete(directory,true); }

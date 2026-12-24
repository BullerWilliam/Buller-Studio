using System.IO;
using BullerStudio.Models;
using BullerStudio.Services;
var directory=Path.Combine(Path.GetTempPath(),"BullerPngContent-"+Guid.NewGuid().ToString("N"));
var assets=Path.Combine(directory,"assets");
Directory.CreateDirectory(Path.Combine(assets,"nested"));
var scene=new GameProject { ProjectPath=directory };
var expectedBytes=new Dictionary<string,byte[]>(StringComparer.Ordinal);
void Add(string name,string encoded,bool registered=true)
{
    var bytes=Convert.FromBase64String(encoded);
    File.WriteAllBytes(Path.Combine(assets,name.Replace('/',Path.DirectorySeparatorChar)),bytes);
    expectedBytes.Add(name,bytes);
    if(registered) scene.Assets.Add(new ProjectAsset {Name=Path.GetFileName(name),RelativePath="assets/"+name});
}
const string rgba="iVBORw0KGgoAAAANSUhEUgAAAAIAAAAFCAYAAABvsz2cAAAAFUlEQVR4nGNg4BZT1DF38mXcfeziHR0gYNom2qNSAAAAFklEQVQNBczf/jCyfwECFhBPR+f5cwCVNBXRj8rx1wAAAABJRU5ErkJggg==";
const string rgb="iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAIAAACQd1PeAAAABklEQVR4nGPgUbLFz2qFAAAABklEQVQAAACkAGc9URiHAAAAAElFTkSuQmCC";
try
{
    Add("sample.png",rgba);
    Add("nested/space name.png",rgb);
    Add("gray.png","iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAAAAAA6fptVAAAABUlEQVR4nGPwBVz/zJAAAAAFSURBVAAATwBOpi7/owAAAABJRU5ErkJggg==");
    Add("grayalpha.png","iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAABUlEQVR4nGMQjw/sVUIAAAAGSURBVAYAAIwAc8eMOL8AAAAASUVORK5CYII=");
    Add("trns.png","iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAAAAAA6fptVAAAAAnRSTlMAAQGU/a4AAAAFSURBVHicY2AEWrl2HAAAAAVJREFUAAADAAKgxIa8AAAAAElFTkSuQmCC");
    Add("interlaced.png","iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAFoEvQfAAAABklEQVR4nGNgZGIAGGFnAAAAB0lEQVRmAQAAGQAL7kkwKQAAAABJRU5ErkJggg==");
    Add("wide.png","iVBORw0KGgoAAAANSUhEUgAAAgEAAAABCAYAAABHeX1IAAAAC0lEQVR4nGNgGAWjYBSMgsGol/EAAAAMSURBVFEwCkbBiAQACAUAAV2+KowAAAAASUVORK5CYII=");
    Add("unregistered.png",rgba,false);
    Add("overscan.png","iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADklEQVR4nGNgZGJmYQAAACQAC+6baLUAAAAASUVORK5CYII=");
    Add("shortscan.png","iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADElEQVR4nGNgZGIGAAAOAAfXb+R4AAAAAElFTkSuQmCC");
    Add("badfilter.png","iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR4nGNlZGJmAQAAMgAQvw7tDQAAAABJRU5ErkJggg==");
    Add("badadler.png","iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR4nGNgZGJmAQAAGQAAcIifLAAAAABJRU5ErkJggg==");
    var damaged=Convert.FromBase64String(rgba);
    damaged[45]^=1;
    Add("badcrc.png",Convert.ToBase64String(damaged));
    Add("truncated.png",Convert.ToBase64String(Convert.FromBase64String(rgba)[..^3]));
    Add("trailing.png",Convert.ToBase64String([..Convert.FromBase64String(rgba),0]));
    File.WriteAllBytes(Path.Combine(directory,"outside.png"),Convert.FromBase64String(rgba));
    scene.Assets.Add(new ProjectAsset {Name="outside.png",RelativePath="../outside.png"});
    bool linked=false;
    try
    {
        File.CreateSymbolicLink(Path.Combine(assets,"linked.png"),Path.Combine(directory,"outside.png"));
        scene.Assets.Add(new ProjectAsset {Name="linked.png",RelativePath="assets/linked.png"});
        linked=true;
    }
    catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or PlatformNotSupportedException) {}
    using(var oversized=File.Create(Path.Combine(assets,"oversized.png"))) oversized.SetLength(4*1024*1024+1);
    scene.Assets.Add(new ProjectAsset {Name="oversized.png",RelativePath="assets/oversized.png"});
    var module=new SceneNode {Type="ModuleScript",Name="PngState"};
    scene.ReplicatedStorage.Children.Add(module);
    scene.Scripts.Add(new GameScript {Id=module.Id,Name=module.Name,Source="return {}"});
    var lua=new GameScript {Source="""
        local a=game:GetService("AssetService")
        local content=Content.fromUri("rbxasset://assets/sample.png")
        local image=a:CreateEditableImageAsync(content)
        assert(typeof(image)=="EditableImage" and image.Size==Vector2.new(2,5))
        local bytes=image:ReadPixelsBuffer(Vector2.zero,image.Size)
        for y=0,4 do for i=0,7 do
            assert(buffer.readu8(bytes,y*8+i)==((i+y*17)*11)%256)
        end end
        local function verify(path,color)
            local copy=a:CreateEditableImageAsync(Content.fromUri("rbxasset://assets/"..path))
            assert(copy.Size==Vector2.one and buffer.readu32(copy:ReadPixelsBuffer(Vector2.zero,Vector2.one),0)==color)
        end
        verify("nested/space%20name.png",0xff38220c)
        verify("gray.png",0xff4d4d4d)
        verify("grayalpha.png",0x5b171717)
        local blank=buffer.create(4)
        image:WritePixelsBuffer(Vector2.zero,Vector2.one,blank)
        local copy=a:CreateEditableImageAsync(content)
        assert(buffer.readu32(copy:ReadPixelsBuffer(Vector2.zero,Vector2.one),0)==0x21160b00)
        for _,name in ipairs({"trns.png","interlaced.png","wide.png","badcrc.png","truncated.png","trailing.png","overscan.png","shortscan.png","badfilter.png","badadler.png","unregistered.png","missing.png","oversized.png","../outside.png","%2e%2e/outside.png","sample.png?query","sample.png#fragment"}) do
            assert(not pcall(function() a:CreateEditableImageAsync(Content.fromUri("rbxasset://assets/"..name)) end),name)
        end
        assert(not pcall(function() a:CreateEditableImageAsync(Content.fromUri("https://example.invalid/sample.png")) end))
        assert(not pcall(function() a:CreateEditableImageAsync(Content.fromUri("file:///outside.png")) end))
        assert(not pcall(function() a:CreateEditableImageAsync(Content.fromAssetId(123)) end))
        assert(not pcall(function() a:CreateEditableImageAsync(content,{Size=Vector2.one}) end))
        require(game.ReplicatedStorage.PngState).image=copy
        print("LOCAL_PNG_CONTENT_OK")
        """+(linked?"\nassert(not pcall(function() game.AssetService:CreateEditableImageAsync(Content.fromUri('rbxasset://assets/linked.png')) end))\nprint('LOCAL_PNG_LINK_REJECTED')":"")};
    scene.Scripts.Add(lua);
    var logs=new List<string>();
    var runtime=new LuaXRuntime(scene, output: logs.Add);
    runtime.Run(lua.Id);
    if(!logs.Contains("LOCAL_PNG_CONTENT_OK") || (linked&&!logs.Contains("LOCAL_PNG_LINK_REJECTED")) || logs.Any(x=>x.StartsWith(lua.Name+":")))
        throw new Exception(string.Join(Environment.NewLine,logs));
    foreach(var (name,bytes) in expectedBytes)
        if(!File.ReadAllBytes(Path.Combine(assets,name.Replace('/',Path.DirectorySeparatorChar))).SequenceEqual(bytes))
            throw new Exception("Asset bytes changed: "+name);
    File.WriteAllBytes(Path.Combine(assets,"sample.png"),Convert.FromBase64String(rgb));
    lua.Source="""
        local previous=require(game.ReplicatedStorage.PngState).image
        assert(previous.Size==Vector2.new(2,5))
        assert(buffer.readu32(previous:ReadPixelsBuffer(Vector2.zero,Vector2.one),0)==0x21160b00)
        local new=game.AssetService:CreateEditableImageAsync(Content.fromUri("rbxasset://assets/sample.png"))
        assert(new.Size==Vector2.one and buffer.readu32(new:ReadPixelsBuffer(Vector2.zero,Vector2.one),0)==0xff38220c)
        print("LOCAL_PNG_RELOAD_OK")
        """;
    logs.Clear();
    runtime.Run(lua.Id);
    if(!logs.Contains("LOCAL_PNG_RELOAD_OK")) throw new Exception(string.Join(Environment.NewLine,logs));
    Console.WriteLine("LOCAL_PNG_CONTENT_OK");
    Console.WriteLine("LOCAL_PNG_RELOAD_OK");
}
finally {Directory.Delete(directory,true);}

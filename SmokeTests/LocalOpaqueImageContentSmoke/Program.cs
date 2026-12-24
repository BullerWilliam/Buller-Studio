using BullerStudio.Models;
using BullerStudio.Services;
var scene=new GameProject();
var state=new SceneNode {Type="ModuleScript",Name="OpaqueState"};
scene.ReplicatedStorage.Children.Add(state);
scene.Scripts.Add(new GameScript {Id=state.Id,Name=state.Name,Source="return {}"});
var lua=new GameScript {Source="""
    local a=game:GetService("AssetService")
    assert(type(a.CreateDataModelContentAsync)=="function","CreateDataModelContentAsync missing")
    assert(type(a.CreateEditableImageAsync)=="function","CreateEditableImageAsync missing")
    local original=a:CreateEditableImage({Size=Vector2.new(2,1)})
    local bytes=buffer.create(8)
    buffer.writeu32(bytes,0,0x44332211)
    buffer.writeu32(bytes,4,0x88776655)
    original:WritePixelsBuffer(Vector2.zero,original.Size,bytes)
    local object=Content.fromObject(original)
    local result,opaque=a:CreateDataModelContentAsync(object,{})
    assert(result==Enum.CreateContentResult.Success and typeof(opaque)=="Content")
    assert(opaque.SourceType==Enum.ContentSourceType.Opaque and opaque.Object==nil and opaque.Uri==nil)
    local copy=a:CreateEditableImageAsync(object)
    local fromOpaque=a.CreateEditableImageAsync(opaque,{})
    local function verify(image)
        assert(typeof(image)=="EditableImage" and image.Size==Vector2.new(2,1))
        local read=image:ReadPixelsBuffer(Vector2.zero,image.Size)
        assert(buffer.readu32(read,0)==0x44332211 and buffer.readu32(read,4)==0x88776655)
    end
    verify(copy)
    verify(fromOpaque)
    assert(copy~=original and fromOpaque~=original and copy~=fromOpaque)
    buffer.writeu32(bytes,0,0x11223344)
    original:WritePixelsBuffer(Vector2.zero,original.Size,bytes)
    original:Destroy()
    assert(not pcall(function() a:CreateEditableImageAsync(object) end))
    verify(copy)
    verify(fromOpaque)
    copy:WritePixelsBuffer(Vector2.zero,copy.Size,bytes)
    verify(fromOpaque)
    local newCopy=a:CreateEditableImageAsync(opaque)
    verify(newCopy)
    assert(not pcall(function() a:CreateDataModelContentAsync(opaque) end))
    assert(not pcall(function() a:CreateEditableImageAsync(Content.none) end))
    assert(not pcall(function() a:CreateEditableImageAsync(Content.fromAssetId(123)) end))
    assert(not pcall(function() a:CreateEditableImageAsync({SourceType="Opaque"}) end))
    assert(not pcall(function() a:CreateEditableImageAsync(opaque,{Size=Vector2.one}) end))
    assert(not pcall(function() a:CreateDataModelContentAsync(Content.fromObject(copy),{Bad=true}) end))
    assert(not pcall(function() opaque.Object=copy end))
    assert(not pcall(rawset,opaque,"Uri","unexpected"))
    local result2,second=a:CreateDataModelContentAsync(Content.fromObject(fromOpaque))
    assert(result2==Enum.CreateContentResult.Success and second~=opaque)
    copy:Destroy();fromOpaque:Destroy();newCopy:Destroy()
    local held={}
    for i=1,8 do held[i]=a:CreateEditableImage() assert(held[i]) end
    assert(a:CreateEditableImageAsync(opaque)==nil,"editable budget shared")
    assert(a:CreateEditableImageAsync(Content.fromObject(held[1]))==nil,"object budget shared")
    held[8]:Destroy()
    local tiny=a:CreateEditableImageAsync(opaque)
    assert(tiny and tiny.Size==Vector2.new(2,1))
    tiny:Destroy()
    local largeContent=Content.fromObject(held[1])
    local snapshots={}
    for i=1,7 do
        local code,value=a:CreateDataModelContentAsync(largeContent)
        assert(code==Enum.CreateContentResult.Success and value.SourceType==Enum.ContentSourceType.Opaque)
        snapshots[i]=value
    end
    local exhausted,empty=a:CreateDataModelContentAsync(largeContent)
    assert(exhausted==Enum.CreateContentResult.StorageLimitExceeded and empty==Content.none)
    assert(held[1]:ReadPixelsBuffer(Vector2.zero,Vector2.one)~=nil)
    for i=1,7 do held[i]:Destroy() end
    require(game.ReplicatedStorage.OpaqueState).content=opaque
    print("LOCAL_OPAQUE_IMAGE_CONTENT_OK")
    """};
scene.Scripts.Add(lua);
var logs=new List<string>();
var runtime=new LuaXRuntime(scene, output: logs.Add);
runtime.Run(lua.Id);
if (!logs.Contains("LOCAL_OPAQUE_IMAGE_CONTENT_OK")) throw new Exception(string.Join(Environment.NewLine,logs));
lua.Source="""
    local a=game:GetService("AssetService")
    local previous=require(game.ReplicatedStorage.OpaqueState).content
    assert(previous.SourceType==Enum.ContentSourceType.Opaque)
    assert(not pcall(function() a:CreateEditableImageAsync(previous) end))
    local fresh=a:CreateEditableImage()
    assert(fresh)
    local current=Content.fromObject(fresh)
    for i=1,8 do
        local result,value=a:CreateDataModelContentAsync(current)
        assert(result==Enum.CreateContentResult.Success and value.SourceType==Enum.ContentSourceType.Opaque)
    end
    local result,empty=a:CreateDataModelContentAsync(current)
    assert(result==Enum.CreateContentResult.StorageLimitExceeded and empty==Content.none)
    print("LOCAL_OPAQUE_IMAGE_RESET_OK")
    """;
logs.Clear();
runtime.RunAll();
if(!logs.Contains("LOCAL_OPAQUE_IMAGE_RESET_OK")) throw new Exception(string.Join(Environment.NewLine,logs));
lua.Source="""
    local a=game:GetService("AssetService")
    local fresh=a:CreateEditableImage({Size=Vector2.one})
    local wrapped=Content.fromObject(fresh)
    local contents={}
    for i=1,128 do
        local code,value=a:CreateDataModelContentAsync(wrapped)
        assert(code==Enum.CreateContentResult.Success)
        contents[i]=value
    end
    local code,value=a:CreateDataModelContentAsync(wrapped)
    assert(code==Enum.CreateContentResult.StorageLimitExceeded and value==Content.none)
    local images={fresh}
    for i=2,128 do
        images[i]=a:CreateEditableImageAsync(contents[i])
        assert(images[i])
    end
    assert(a:CreateEditableImageAsync(contents[1])==nil)
    images[1]:Destroy()
    assert(a:CreateEditableImageAsync(contents[1])~=nil)
    print("LOCAL_OPAQUE_IMAGE_ITEM_LIMIT_OK")
    """;
logs.Clear();
runtime.RunAll();
if(!logs.Contains("LOCAL_OPAQUE_IMAGE_ITEM_LIMIT_OK")) throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LOCAL_OPAQUE_IMAGE_CONTENT_OK");
Console.WriteLine("LOCAL_OPAQUE_IMAGE_RESET_OK");
Console.WriteLine("LOCAL_OPAQUE_IMAGE_ITEM_LIMIT_OK");

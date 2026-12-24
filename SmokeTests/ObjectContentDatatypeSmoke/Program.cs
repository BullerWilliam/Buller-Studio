using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
var lua=new GameScript {Source="""
    assert(type(Content.fromObject)=="function","Content.fromObject absent")
    local assets=game:GetService("AssetService")
    local a=assets:CreateEditableImage({Size=Vector2.one})
    local b=assets:CreateEditableImage({Size=Vector2.one})
    local x=Content.fromObject(a)
    local y=Content.fromObject(a)
    local z=Content.fromObject(b)
    assert(typeof(x)=="Content" and x.SourceType==Enum.ContentSourceType.Object and x.Uri==nil and x.Object==a)
    assert(x==y and x~=z and x~=Content.none and x~=Content.fromAssetId(123))
    assert(Content.none.Object==nil and Content.fromAssetId(123).Object==nil)
    local rgba=buffer.create(4)
    buffer.writeu32(rgba,0,0x44332211)
    x.Object:WritePixelsBuffer(Vector2.zero,Vector2.one,rgba)
    assert(buffer.readu32(a:ReadPixelsBuffer(Vector2.zero,Vector2.one),0)==0x44332211)
    assert(buffer.readu32(y.Object:ReadPixelsBuffer(Vector2.zero,Vector2.one),0)==0x44332211)
    assert(not pcall(Content.fromObject,nil) and not pcall(Content.fromObject,{ClassName="EditableImage"}))
    assert(not pcall(Content.fromObject,"rbxassetid://123") and not pcall(Content.fromObject,workspace))
    assert(not pcall(function() x.Object=b end) and x.Object==a)
    assert(not pcall(rawset,x,"Object",b) and x.Object==a)
    assert(not pcall(setmetatable,x,{}) and x.SourceType==Enum.ContentSourceType.Object)
    assert(not pcall(table.insert,x,"bad"),"no native table insertion")
    assert(not pcall(table.clear,x),"no native table clearing")
    local rig=Instance.new("Model",workspace)
    local m=Instance.new("CharacterMesh",rig)
    m.MeshId=123
    assert(not pcall(function() m.MeshContent=x end) and m.MeshId==123)
    a:Destroy()
    assert(x.Object==a and not pcall(function() x.Object:ReadPixelsBuffer(Vector2.zero,Vector2.one) end))
    assert(not pcall(Content.fromObject,a))
    b:Destroy()
    print("OBJECT_CONTENT_DATATYPE_OK")
    """};
scene.Scripts.Add(lua);
var logs=new List<string>();
var runtime=new LuaXRuntime(scene, output: logs.Add);
runtime.Run(lua.Id);
if (!logs.Contains("OBJECT_CONTENT_DATATYPE_OK")) throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("OBJECT_CONTENT_DATATYPE_OK");

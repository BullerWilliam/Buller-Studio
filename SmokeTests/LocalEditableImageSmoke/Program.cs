using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
var module=new SceneNode {Type="ModuleScript",Name="EditableImageState"};
scene.ReplicatedStorage.Children.Add(module);
scene.Scripts.Add(new GameScript {Id=module.Id,Name=module.Name,Source="return {}"});
var lua=new GameScript {Source="""
    local a=game:GetService("AssetService")
    assert(a==game.AssetService and a==game:FindService("AssetService"))
    local image=a:CreateEditableImage({Size=Vector2.new(3,2)})
    assert(typeof(image)=="EditableImage" and image.Size==Vector2.new(3,2))
    assert(a:IsA("AssetService") and image:IsA("EditableImage") and image:IsA("Object") and not image:IsA("Instance"))
    assert(image.Parent==nil and not pcall(function() image.Size=Vector2.one end))
    assert(Instance.new("EditableImage")==nil)
    local blank=image:ReadPixelsBuffer(Vector2.zero,image.Size)
    assert(typeof(blank)=="buffer" and buffer.len(blank)==24)
    assert(buffer.readu32(blank,0)==0 and buffer.readu32(blank,20)==0)
    local pixels=buffer.create(16)
    for i=0,15 do buffer.writeu8(pixels,i,i+1) end
    image:WritePixelsBuffer(Vector2.new(1,0),Vector2.new(2,2),pixels)
    buffer.writeu8(pixels,0,99)
    local whole=image:ReadPixelsBuffer(Vector2.zero,image.Size)
    assert(buffer.readu32(whole,0)==0 and buffer.readu8(whole,4)==1 and buffer.readu8(whole,11)==8)
    assert(buffer.readu32(whole,12)==0 and buffer.readu8(whole,16)==9 and buffer.readu8(whole,23)==16)
    buffer.writeu8(whole,4,99)
    assert(buffer.readu8(image:ReadPixelsBuffer(Vector2.new(1,0),Vector2.one),0)==1)
    assert(not pcall(function() image:WritePixelsBuffer(Vector2.zero,Vector2.one,pixels) end))
    assert(not pcall(function() image:ReadPixelsBuffer(Vector2.new(2,0),Vector2.new(2,1)) end))
    assert(not pcall(function() image:ReadPixelsBuffer(Vector2.new(-1,0),Vector2.one) end))
    assert(not pcall(function() image:ReadPixelsBuffer(Vector2.zero,Vector2.new(1.5,1)) end))
    local over=Enum.ImageCombineType.Overwrite
    local blend=Enum.ImageCombineType.BlendSourceOver
    image:DrawRectangle(Vector2.new(-1,1),Vector2.new(3,2),Color3.new(1,0,0),.5)
    local red=image:ReadPixelsBuffer(Vector2.new(0,1),Vector2.one)
    assert(buffer.readu8(red,0)==255 and buffer.readu8(red,1)==0 and buffer.readu8(red,2)==0 and buffer.readu8(red,3)==128)
    image:DrawRectangle(Vector2.new(0,1),Vector2.one,Color3.new(0,0,1),.5,blend)
    local mixed=image:ReadPixelsBuffer(Vector2.new(0,1),Vector2.one)
    assert(buffer.readu8(mixed,0)==85 and buffer.readu8(mixed,1)==0 and buffer.readu8(mixed,2)==170 and buffer.readu8(mixed,3)==192)
    assert(not pcall(function() image:DrawRectangle(Vector2.zero,Vector2.one,Color3.new(),0,Enum.ImageCombineType.Add) end))
    local source=a:CreateEditableImage({Size=Vector2.new(3,1)})
    local line=buffer.create(12)
    for i=0,2 do buffer.writeu8(line,i*4,i+1); buffer.writeu8(line,i*4+3,255) end
    source:WritePixelsBuffer(Vector2.zero,source.Size,line)
    source:DrawImage(Vector2.new(1,0),source,over)
    local copied=source:ReadPixelsBuffer(Vector2.zero,source.Size)
    assert(buffer.readu8(copied,0)==1 and buffer.readu8(copied,4)==1 and buffer.readu8(copied,8)==2)
    image:DrawImage(Vector2.new(-1,0),source,over,Enum.ImageAlphaType.Default)
    local clipped=image:ReadPixelsBuffer(Vector2.zero,Vector2.new(2,1))
    assert(buffer.readu8(clipped,0)==1 and buffer.readu8(clipped,4)==2)
    assert(not pcall(function() image:DrawImage(Vector2.zero,source) end))
    assert(not pcall(function() a:CreateEditableImage({Size=Vector2.new(513,1)}) end))
    assert(not pcall(function() a:CreateEditableImage({Size=Vector2.new(0,1)}) end))
    source:Destroy()
    source:Destroy()
    assert(not pcall(function() source:ReadPixelsBuffer(Vector2.zero,Vector2.one) end))
    assert(not pcall(function() image:DrawImage(Vector2.zero,source,over) end))
    image:Destroy()
    local images={}
    for i=1,8 do
        images[i]=a:CreateEditableImage()
        assert(images[i] and images[i].Size==Vector2.new(512,512))
    end
    assert(a:CreateEditableImage()==nil,"budget")
    images[1]:Destroy()
    images[1]=a:CreateEditableImage()
    assert(images[1],"budget reclaimed")
    for _,item in ipairs(images) do item:Destroy() end
    require(game.ReplicatedStorage.EditableImageState).image=a:CreateEditableImage()
    print("LOCAL_EDITABLE_IMAGE_OK")
    """};
scene.Scripts.Add(lua);
var logs=new List<string>();
var runtime=new LuaXRuntime(scene, output: logs.Add);
runtime.Run(lua.Id);
if (!logs.SequenceEqual(["LOCAL_EDITABLE_IMAGE_OK",$"{lua.Name} finished."])) throw new Exception(string.Join(Environment.NewLine,logs));
lua.Source="""
    local state=require(game.ReplicatedStorage.EditableImageState)
    assert(state.image~=nil)
    assert(not pcall(function() state.image:ReadPixelsBuffer(Vector2.zero,Vector2.one) end))
    assert(game.AssetService:CreateEditableImage()~=nil)
    print("LOCAL_EDITABLE_IMAGE_RESET_OK")
    """;
logs.Clear();
runtime.RunAll();
if (!logs.SequenceEqual(["LOCAL_EDITABLE_IMAGE_RESET_OK"])) throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LOCAL_EDITABLE_IMAGE_OK");
Console.WriteLine("LOCAL_EDITABLE_IMAGE_RESET_OK");

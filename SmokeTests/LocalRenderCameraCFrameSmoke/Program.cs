using System.Numerics;
using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var camera = new SceneNode { Type = "Camera", Name = "Camera", Position = [99,99,99] };
var collision = new SceneNode { Type = "Folder", Name = "GetRenderCFrame" };
camera.Children.Add(collision);
scene.Workspace.Children.Add(camera);
var other = new SceneNode { Type = "Camera", Name = "OtherCamera" };
scene.ReplicatedStorage.Children.Add(other);
var script = new GameScript { Source = """
    assert(type(workspace.Camera.GetRenderCFrame)=="function","GetRenderCFrame missing")
    local c=workspace.CurrentCamera
    assert(c==workspace.Camera,"CurrentCamera missing before first frame")
    assert(c:FindFirstChild("GetRenderCFrame").ClassName=="Folder")
    local a=c:GetRenderCFrame()
    assert(typeof(a)=="CFrame")
    assert(a.Position==Vector3.new(1,2,3) and a.LookVector==Vector3.new(0,0,-1))
    assert(a.RightVector==Vector3.new(1,0,0) and a.UpVector==Vector3.new(0,1,0))
    local b=c.GetRenderCFrame()
    assert(b.Position==Vector3.new(4,5,6) and b.LookVector==Vector3.new(1,0,0))
    assert(b.UpVector==Vector3.new(0,0,1) and b.RightVector==Vector3.new(0,-1,0))
    assert(a.Position==Vector3.new(1,2,3))
    assert(c.Position==Vector3.new(99,99,99))
    assert(not pcall(function() c:GetRenderCFrame(1) end))
    assert(not pcall(function() game.ReplicatedStorage.OtherCamera:GetRenderCFrame() end))
    assert(not pcall(function() c:GetRenderCFrame() end))
    assert(not pcall(function() c:GetRenderCFrame() end))
    assert(not pcall(function() c:GetRenderCFrame() end))
    print("LOCAL_RENDER_CAMERA_CFRAME_OK")
    """ };
scene.Scripts.Add(script);
var logs = new List<string>();
var runtime = new LuaXRuntime(scene, output: logs.Add);
var reads = 0;
Func<SceneNode, (Vector3 Position, Vector3 LookDirection, Vector3 UpDirection)?> provider = node =>
{
    if (!ReferenceEquals(node, camera)) throw new Exception("wrong rendered camera");
    return ++reads switch
    {
        1 => (new Vector3(1,2,3), new Vector3(0,0,-8), new Vector3(0,2,0)),
        2 => (new Vector3(4,5,6), new Vector3(2,0,0), new Vector3(1,0,3)),
        3 => (Vector3.Zero, Vector3.UnitX, Vector3.UnitX),
        4 => (new Vector3(float.NaN,0,0), Vector3.UnitZ, Vector3.UnitY),
        _ => null
    };
};
typeof(LuaXRuntime).GetMethod("SetLocalRenderedCameraPose")?.Invoke(runtime, [provider]);
runtime.Run(script.Id);
if (!logs.SequenceEqual(["LOCAL_RENDER_CAMERA_CFRAME_OK", $"{script.Name} finished."]) || reads!=5)
    throw new Exception(string.Join(" | ", logs) + $" (renderer reads {reads})");
Console.WriteLine("LOCAL_RENDER_CAMERA_CFRAME_OK");

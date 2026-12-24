using System.Numerics;
using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var camera = new SceneNode { Type = "Camera", Name = "Camera", Position = [99,99,99] };
camera.Children.Add(new SceneNode { Type = "Folder", Name = "WorldToViewportPoint" });
scene.Workspace.Children.Add(camera);
var other = new SceneNode { Type = "Camera", Name = "OtherCamera" };
scene.ReplicatedStorage.Children.Add(other);
scene.Workspace.Children.Add(new SceneNode { Type = "Part", Name = "Occluder", Position = [2,3,-2], Size = [10,10,1] });
var script = new GameScript { Source = """
    local c=workspace.CurrentCamera
    assert(c==workspace.Camera and type(c.WorldToViewportPoint)=="function","WorldToViewportPoint missing")
    assert(c:FindFirstChild("WorldToViewportPoint").ClassName=="Folder")
    local point,onScreen=c:WorldToViewportPoint(Vector3.new(2,3,-7))
    assert(typeof(point)=="Vector3" and type(onScreen)=="boolean")
    assert(point==Vector3.new(400,300,10) and onScreen,"center in front")
    local outside,visible=c.WorldToViewportPoint(Vector3.new(12,3,-7))
    assert(outside==Vector3.new(850,300,10) and not visible,"outside viewport")
    local behind,seen=c:WorldToViewportPoint(Vector3.new(2,3,13))
    assert(behind==Vector3.new(400,300,-10) and not seen,"behind camera")
    local rotated,valid=c:WorldToViewportPoint(Vector3.new(9,8,7))
    assert(rotated==Vector3.new(20,30,4) and valid,"new renderer pose and bounds")
    local edge,onscreen=c:WorldToViewportPoint(Vector3.new(9,8,8))
    assert(edge==Vector3.new(200,20,4) and not onscreen,"extent boundary")
    assert(point==Vector3.new(400,300,10))
    assert(not pcall(function() c:WorldToViewportPoint({X=2,Y=3,Z=-7}) end))
    assert(not pcall(function() c:WorldToViewportPoint(Vector3.new(0,0,0),1) end))
    assert(not pcall(function() c:WorldToViewportPoint(Vector3.new(0/0,0,0)) end))
    assert(not pcall(function() game.ReplicatedStorage.OtherCamera:WorldToViewportPoint(Vector3.zero) end))
    assert(not pcall(function() c:WorldToViewportPoint(Vector3.new(1,1,1)) end))
    assert(not pcall(function() c:WorldToViewportPoint(Vector3.new(1,1,1)) end))
    assert(not pcall(function() c:WorldToViewportPoint(Vector3.new(1,1,1)) end))
    assert(not pcall(function() c:WorldToViewportPoint(Vector3.new(1,1,1)) end))
    print("LOCAL_WORLD_TO_VIEWPORT_POINT_OK")
    """ };
scene.Scripts.Add(script);
var logs = new List<string>();
var runtime = new LuaXRuntime(scene, output: logs.Add);
var reads = 0;
Func<SceneNode, Vector3, (Vector2 Point, Vector3 Position, Vector3 LookDirection, double Width, double Height)?> provider = (node, world) =>
{
    if (!ReferenceEquals(node, camera)) throw new Exception("wrong rendered camera");
    return ++reads switch
    {
        1 when world == new Vector3(2,3,-7) => (new Vector2(400,300), new Vector3(2,3,3), new Vector3(0,0,-8), 800,600),
        2 when world == new Vector3(12,3,-7) => (new Vector2(850,300), new Vector3(2,3,3), new Vector3(0,0,-8), 800,600),
        3 when world == new Vector3(2,3,13) => (new Vector2(400,300), new Vector3(2,3,3), new Vector3(0,0,-8), 800,600),
        4 when world == new Vector3(9,8,7) => (new Vector2(20,30), new Vector3(5,8,7), new Vector3(2,0,0), 200,100),
        5 when world == new Vector3(9,8,8) => (new Vector2(200,20), new Vector3(5,8,7), new Vector3(2,0,0), 200,100),
        6 => (new Vector2(float.NaN,10), Vector3.Zero, -Vector3.UnitZ, 800,600),
        7 => (new Vector2(10,10), Vector3.Zero, Vector3.Zero, 800,600),
        8 => (new Vector2(10,10), Vector3.Zero, -Vector3.UnitZ, 0,600),
        9 => null,
        _ => throw new Exception("unexpected projection " + world)
    };
};
typeof(LuaXRuntime).GetMethod("SetLocalViewportProjection")?.Invoke(runtime, [provider]);
runtime.Run(script.Id);
if (!logs.SequenceEqual(["LOCAL_WORLD_TO_VIEWPORT_POINT_OK", $"{script.Name} finished."]) || reads!=9)
    throw new Exception(string.Join(" | ", logs) + $" (renderer reads {reads})");
Console.WriteLine("LOCAL_WORLD_TO_VIEWPORT_POINT_OK");

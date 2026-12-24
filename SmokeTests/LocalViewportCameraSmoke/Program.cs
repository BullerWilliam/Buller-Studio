using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();GameProjectStore.EnsureProject(scene);
Run(scene,"""
    local g=Instance.new("ScreenGui",game.StarterGui);g.Name="CameraGui"
    local v=Instance.new("ViewportFrame",g);v.Name="Preview"
    local cam=Instance.new("ViewportCamera",v)
    assert(cam and cam:IsA("Camera") and cam:IsA("PVInstance") and cam.ClassName=="ViewportCamera","create inherited viewport camera")
    cam.Name="PreviewCamera"
    assert(cam.Parent==v and workspace.CurrentCamera~=cam)
    local changed=0;cam:GetPropertyChangedSignal("CFrame"):Connect(function() changed=changed+1 end)
    cam.CFrame=CFrame.new(12,5,8)*CFrame.Angles(math.rad(12),math.rad(35),math.rad(-18))
    cam.FieldOfView=90
    assert(changed==1 and not pcall(function() cam.ViewportSize=Vector2.zero end) and not pcall(function() cam.FieldOfView="bad" end))
    local expected=cam.CFrame
    local point,onScreen=cam:WorldToViewportPoint(expected:PointToWorldSpace(Vector3.new(0,0,-10)))
    assert((point-Vector3.new(.5,.5,10)).Magnitude<.0001 and onScreen,"center projection")
    point,onScreen=cam:WorldToViewportPoint(expected:PointToWorldSpace(Vector3.new(5,5,-10)))
    assert((point-Vector3.new(.75,.25,10)).Magnitude<.0001 and onScreen,"mixed-angle projection")
    point,onScreen=cam:WorldToViewportPoint(expected:PointToWorldSpace(Vector3.new(20,0,-10)))
    assert(math.abs(point.X-1.5)<.0001 and not onScreen)
    point,onScreen=cam:WorldToViewportPoint(expected:PointToWorldSpace(Vector3.new(0,0,10)))
    assert(point.Z<0 and not onScreen)
    assert((cam:GetRenderCFrame().Position-expected.Position).Magnitude<.0001 and cam.ViewportSize==Vector2.new(1,1))
    local legacy=Instance.new("Camera",v)
    v.CurrentCamera=legacy;assert(v.CurrentCamera==legacy)
    legacy:Destroy();assert(v.CurrentCamera==nil)
    v.CurrentCamera=cam
    assert(v.CurrentCamera==cam and not pcall(function() v.CurrentCamera=Instance.new("Part") end) and v.CurrentCamera==cam)
    local f=Instance.new("Folder",workspace); f.Name="AuthoredCameras"
    local thumbnail=Instance.new("ViewportCamera",f); thumbnail.Name="ThumbnailCamera"
    thumbnail.CFrame=CFrame.new(1,2,3)
    assert(thumbnail.Parent==f)
    local clone=v:Clone();clone.Name="Copy";clone:SetProperty("Parent",g)
    assert(clone.CurrentCamera and clone.CurrentCamera~=cam and clone.CurrentCamera.Parent==clone and clone.CurrentCamera:IsA("ViewportCamera"),"clone camera remapped")
    clone.CurrentCamera:Destroy()
    assert(clone.CurrentCamera==nil and v.CurrentCamera==cam)
    print("LOCAL_VIEWPORT_CAMERA_OK")
    ""","LOCAL_VIEWPORT_CAMERA_OK");
var preview=GameProjectStore.Flatten(scene).Single(n=>n.Name=="Preview");
var camera=preview.Children.Single(n=>n.Type=="ViewportCamera");
if(preview.ViewportCurrentCameraId!=camera.Id||camera.FieldOfView!=90||!camera.Position.SequenceEqual([12f,5,8])||
    scene.Workspace.Children.Count(n=>n.Type=="Camera")!=1)throw new Exception($"Authored camera state not persisted: ref={preview.ViewportCurrentCameraId}, camera={camera.Id}, fov={camera.FieldOfView}, pos={string.Join(",",camera.Position)}, mains={scene.Workspace.Children.Count(n=>n.Type=="Camera")}.");
var restored=JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(scene,GameProjectStore.JsonOptions),GameProjectStore.JsonOptions)!;GameProjectStore.EnsureProject(restored);
Run(restored,"""
    local v=game.StarterGui.CameraGui.Preview
    local c=v.CurrentCamera;assert(c and c==v.PreviewCamera and c.FieldOfView==90)
    assert(workspace.AuthoredCameras.ThumbnailCamera:IsA("ViewportCamera"))
    local n,visible=c:WorldToViewportPoint(c.CFrame:PointToWorldSpace(Vector3.new(0,0,-20)))
    assert((n-Vector3.new(.5,.5,20)).Magnitude<.0001 and visible)
    print("LOCAL_VIEWPORT_CAMERA_RELOAD_OK")
    ""","LOCAL_VIEWPORT_CAMERA_RELOAD_OK");
static void Run(GameProject scene,string source,string sentinel)
{
    scene.Scripts.Clear();var script=new GameScript{Source=source};scene.Scripts.Add(script);var logs=new List<string>();
    new LuaXRuntime(scene,output:logs.Add).Run(script.Id);
    if(!logs.SequenceEqual([sentinel,$"{script.Name} finished."]))throw new Exception(string.Join(Environment.NewLine,logs));
    Console.WriteLine(sentinel);
}

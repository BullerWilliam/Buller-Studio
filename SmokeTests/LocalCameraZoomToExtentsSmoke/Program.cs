using System.Numerics;
using BullerStudio.Models;
using BullerStudio.Services;
var project = new GameProject();
var camera = new SceneNode { Type = "Camera", Name = "Camera", CameraMode = "Custom", FieldOfView = 70 };
project.Workspace.Children.Add(camera);
var script = new GameScript { Source = """
local c=workspace.CurrentCamera
local function near(a,b) return (a-b).Magnitude<.0002 end
local function test(cam,cf,size,aspect,nearPlane)
 local old=cam.CFrame
 local calls=0
 local connection=cam:GetPropertyChangedSignal("CFrame"):Connect(function() calls=calls+1 end)
 cam:ZoomToExtents(cf,size)
 local fitted=cam.CFrame
 assert(near(fitted.LookVector,old.LookVector) and near(fitted.UpVector,old.UpVector),"rotation changed")
 local focal=math.tan(math.rad(cam.FieldOfView/2))
 for _,x in ipairs({-1,1}) do
  for _,y in ipairs({-1,1}) do
   for _,z in ipairs({-1,1}) do
    local world=cf*Vector3.new(x*size.X/2,y*size.Y/2,z*size.Z/2)
    local p=fitted:PointToObjectSpace(world)
    local depth=-p.Z
    assert(depth>=nearPlane,"near-plane clipping")
    assert(math.abs(p.X)<=depth*focal*aspect and math.abs(p.Y)<=depth*focal,"corner cropped "..tostring(p).." fov="..tostring(cam.FieldOfView).." aspect="..tostring(aspect))
   end
  end
 end
 assert(calls==1,"one CFrame signal")
 cam:ZoomToExtents(cf,size)
 assert(calls==1,"repeat should not signal changed")
 connection:Disconnect()
end
assert(c.ViewportSize==Vector2.new(1200,600),"actual startup viewport")
c.CFrame=CFrame.new(80,30,40)*CFrame.fromOrientation(.3,.4,.7)
test(c,CFrame.new(10,12,8)*CFrame.fromOrientation(.2,-.8,.4),Vector3.new(10,40,18),2,.5)
c.FieldOfView=35
test(c,CFrame.new(-15,8,7)*CFrame.fromOrientation(1,.4,-.8),Vector3.new(45,2,20),2,.5)
local v=Instance.new("ViewportCamera")
v.CFrame=CFrame.new(2,5,4)*CFrame.fromOrientation(.9,-.3,.1)
test(v,CFrame.new(11,22,33),Vector3.new(25,2,4),1,.01)
local before=c.CFrame
assert(not pcall(function() c:ZoomToExtents(CFrame.new(),Vector3.new(-2,3,4)) end),"negative size")
assert(not pcall(function() c:ZoomToExtents(Vector3.new(),Vector3.new()) end),"wrong frame")
assert(not pcall(function() c:ZoomToExtents(CFrame.new(2000000,0,0),Vector3.new(5,5,5)) end),"position bounds")
assert(not pcall(function() c:ZoomToExtents(CFrame.new()) end),"missing size")
assert(c.CFrame==before,"invalid calls mutated pose")
v:Destroy()
assert(not pcall(function() v:ZoomToExtents(CFrame.new(),Vector3.new(1,1,1)) end),"stale camera")
print("LOCAL_CAMERA_ZOOM_TO_EXTENTS_OK")
""" };
project.Scripts.Add(script);
var logs=new List<string>();
var runtime=new LuaXRuntime(project,output:logs.Add);
runtime.SetLocalViewportSizeProvider(n=>ReferenceEquals(n,camera)?(1200d,600d,1d):null);
runtime.SetLocalNearPlaneProvider(n=>ReferenceEquals(n,camera)?.5:null);
runtime.RunAll();
if (!logs.Contains("LOCAL_CAMERA_ZOOM_TO_EXTENTS_OK")) throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LOCAL_CAMERA_ZOOM_TO_EXTENTS_OK");

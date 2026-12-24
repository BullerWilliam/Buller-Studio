using System.Numerics;
using System.Reflection;
using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();var camera=new SceneNode{Type="Camera",Name="Camera",CameraMode="Custom",Position=[1,2,3],Rotation=[0,0,0]};
camera.Children.Add(new SceneNode{Type="Folder",Name="CFrame"});scene.Workspace.Children.Add(camera);
var subject=new SceneNode{Type="Part",Name="SubjectPart",Position=[0,0,0],Anchored=true};scene.Workspace.Children.Add(subject);
var other=new SceneNode{Type="Camera",Name="OtherCamera",Position=[5,6,7]};scene.ReplicatedStorage.Children.Add(other);
var observer=new GameScript{Source="""
local c=workspace.CurrentCamera
assert(typeof(c.CFrame)=="CFrame","main Camera.CFrame missing")
assert(c.CFrame.Position==Vector3.new(1,2,3))
assert(c:FindFirstChild("CFrame").ClassName=="Folder")
assert(game.ReplicatedStorage.OtherCamera.CFrame.Position==Vector3.new(5,6,7))
local function eq(a,b)
 assert((a.Position-b.Position).Magnitude<.0002,"pose position")
 assert((a.LookVector-b.LookVector).Magnitude<.0002,"pose look")
 assert((a.UpVector-b.UpVector).Magnitude<.0002,"pose up")
 assert((a.RightVector-b.RightVector).Magnitude<.0002,"pose right")
end
local changes=0
c:GetPropertyChangedSignal("CFrame"):Connect(function() changes=changes+1 end)
local target=CFrame.new(12,-5,9)*CFrame.fromOrientation(.4,-1.1,.7)
c.CFrame=target
eq(c.CFrame,target);eq(c:GetRenderCFrame(),target)
assert(c.Position==target.Position and changes==1,"one CFrame change")
c.CFrame=c.CFrame;assert(changes==1,"no duplicate")
for i=1,36 do
 local pitch=(i%2==0 and 1 or -1)*(i%9)*math.pi/18
 local yaw=(i-18)*math.pi/19;local roll=(i%13-6)*math.pi/9
 local cf=CFrame.new(i*.3,-i*.2,i*.1)*CFrame.fromOrientation(pitch,yaw,roll)
 c:SetProperty("CFrame",cf)
 eq(c.CFrame,cf);eq(c:GetRenderCFrame(),cf)
end
for _,pitch in ipairs({-math.pi/2,math.pi/2}) do
 local cf=CFrame.new(2,3,4)*CFrame.fromOrientation(pitch,.61,-1.2)
 c.CFrame=cf;eq(c.CFrame,cf);eq(c:GetRenderCFrame(),cf)
end
c.CFrame=CFrame.new(0,0,0);c.CFrame=CFrame.new(.000001,0,0)
assert(c.Position.X>0,"tiny valid translation retained")
local before=c.CFrame
assert(not pcall(function() c.CFrame=Vector3.zero end))
assert(not pcall(function() c.CFrame=CFrame.new(2000000,0,0) end))
eq(c.CFrame,before)
c:SetProperty("Position",Vector3.new(50,60,70));assert(c.CFrame.Position==Vector3.new(50,60,70))
c:SetProperty("Rotation",Vector3.new(20,30,40));eq(c.CFrame,CFrame.new(50,60,70)*CFrame.fromOrientation(math.rad(20),math.rad(30),math.rad(40)))
eq(c:GetRenderCFrame(),c.CFrame)
assert(changes==43,"exact authored CFrame changes: "..changes)
print("LOCAL_MAIN_CAMERA_CFRAME_LUA_OK")
"""};scene.Scripts.Add(observer);
var logs=new List<string>();var runtime=new LuaXRuntime(scene,output:logs.Add);
var poseMath=typeof(LuaXRuntime).Assembly.GetType("BullerStudio.Services.LocalMainCameraPoseMath")?.GetMethod("TryRenderPose",BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic);
(Vector3 Position,Vector3 LookDirection,Vector3 UpDirection)? RendererPose(SceneNode n)
{
    if(!ReferenceEquals(n,camera)||poseMath is null)return null;
    if(n.CameraMode=="Subject")return (new Vector3(7,8,9),-Vector3.UnitX,Vector3.UnitY);
    object?[] args={n,null,null,null};if(!(bool)poseMath.Invoke(null,args)!)return null;
    return ((Vector3)args[1]!, (Vector3)args[2]!, (Vector3)args[3]!);
}
runtime.SetLocalRenderedCameraPose(RendererPose);runtime.Run(observer.Id);
if(!logs.Contains("LOCAL_MAIN_CAMERA_CFRAME_LUA_OK"))throw new Exception(string.Join(" | ",logs));
if(!camera.Position.SequenceEqual([50f,60,70])||!camera.Rotation.SequenceEqual([20f,30,40]))throw new Exception("authored transform not committed");
var raw=new GameScript{Source="""
local c=workspace.CurrentCamera
c.Position=Vector3.new(9,8,7);c.Rotation=Vector3.new(-20,17,45)
assert(c.CFrame.Position==Vector3.new(9,8,7))
assert((c.CFrame.UpVector-(CFrame.fromOrientation(math.rad(-20),math.rad(17),math.rad(45))).UpVector).Magnitude<.0001)
print("LOCAL_MAIN_CAMERA_LEGACY_OK")
"""};scene.Scripts.Add(raw);logs.Clear();runtime.Run(raw.Id);
if(!logs.Contains("LOCAL_MAIN_CAMERA_LEGACY_OK")||!camera.Position.SequenceEqual([9f,8,7])||!camera.Rotation.SequenceEqual([-20f,17,45]))throw new Exception(string.Join(" | ",logs));
camera.Position=[2,4,8];camera.Rotation=[-50,60,25];
var sync=typeof(LuaXRuntime).GetMethod("SynchronizeLocalCameraTransform");
sync?.Invoke(runtime,new object[]{camera});
var host=new GameScript{Source="""
local c=workspace.CurrentCamera
assert(c.CFrame.Position==Vector3.new(2,4,8),"host position sync")
assert((c.CFrame.UpVector-c:GetRenderCFrame().UpVector).Magnitude<.0001,"host roll sync")
assert(c.Position==Vector3.new(2,4,8))
print("LOCAL_MAIN_CAMERA_HOST_OK")
"""};scene.Scripts.Add(host);logs.Clear();runtime.Run(host.Id);runtime.Update(.02f);
if(!logs.Contains("LOCAL_MAIN_CAMERA_HOST_OK")||!camera.Position.SequenceEqual([2f,4,8]))throw new Exception(string.Join(" | ",logs));
camera.CameraMode="Subject";camera.Subject=subject.Id;runtime.SynchronizeExternalProperty(camera,"CameraMode");runtime.SynchronizeExternalProperty(camera,"Subject");
var follow=new GameScript{Source="""
local c=workspace.CurrentCamera
assert(c.CFrame.Position==Vector3.new(7,8,9))
assert((c.CFrame.LookVector-Vector3.new(-1,0,0)).Magnitude<.0001)
assert(not pcall(function() c.CFrame=CFrame.identity end))
assert(c.CFrame.Position==Vector3.new(7,8,9))
c.CameraMode="Custom";c.CFrame=CFrame.new(4,5,6)*CFrame.fromOrientation(.1,.2,.3)
assert(c.CFrame.Position==Vector3.new(4,5,6))
assert((c.CFrame.UpVector-c:GetRenderCFrame().UpVector).Magnitude<.0001)
print("LOCAL_MAIN_CAMERA_SUBJECT_OK")
"""};scene.Scripts.Add(follow);logs.Clear();runtime.Run(follow.Id);
if(!logs.Contains("LOCAL_MAIN_CAMERA_SUBJECT_OK"))throw new Exception(string.Join(" | ",logs));
Console.WriteLine("LOCAL_MAIN_CAMERA_CFRAME_OK");

using System.Numerics;
using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();scene.Workspace.Gravity=0;GameProjectStore.EnsureProject(scene);
var model=new SceneNode{Type="Model",Name="NPC"};var h=new SceneNode{Type="Humanoid",Name="Humanoid",WalkSpeed=10};var root=new SceneNode{Type="Part",Name="HumanoidRootPart",Position=[0,5,0],Size=[2,2,2],Anchored=false};model.Children.AddRange([h,root]);scene.Workspace.Children.Add(model);
var logs=new List<string>();var runtime=new LuaXRuntime(scene,output:logs.Add);var physics=new PhysicsSimulationService(scene,node=>{runtime.SynchronizeExternalProperty(node,"Position");runtime.SynchronizeExternalProperty(node,"Rotation");runtime.SynchronizeExternalProperty(node,"Velocity");});
void Run(string source,string expected)
{
    var s=new GameScript{Source=source};scene.Scripts.Add(s);var prior=logs.Count;runtime.Run(s.Id);
    if(!logs.Skip(prior).Contains(expected))throw new Exception(string.Join(" | ",logs.Skip(prior)));
}
void Step(int count){for(int i=0;i<count;i++){runtime.UpdateBeforePhysics(.02f);physics.Step(.02f);runtime.UpdateAfterPhysicsWithContacts(.02f);}}
Run("""
local h=workspace.NPC.Humanoid
assert(type(h.Move)=="function","Humanoid Move missing")
local named=Instance.new("Folder",h);named.Name="Move";assert(type(h.Move)=="function")
h:Move(Vector3.new(.5,0,0));assert(h:GetMoveVelocity()==Vector3.new(5,0,0) and h.MoveDirection==Vector3.new(1,0,0))
assert(not pcall(function() h:Move({X=1,Y=0,Z=0}) end));assert(not pcall(function() h:Move(Vector3.one,"true") end))
assert(not pcall(function() h:Move(Vector3.one,false,2) end));assert(h:GetMoveVelocity()==Vector3.new(5,0,0))
print("LOCAL_DIRECTIONAL_MOVE_OK")
""","LOCAL_DIRECTIONAL_MOVE_OK");
Step(20);if(Math.Abs(root.Position[0]-2)>.03||Math.Abs(root.Position[2])>.01)throw new Exception($"Actual directional movement was not sustained: {string.Join(',',root.Position)}.");
Run("""
local h=workspace.NPC.Humanoid;h.WalkSpeed=20;assert(h:GetMoveVelocity()==Vector3.new(10,0,0))
h:Move(Vector3.new(3,10,4));local v=h:GetMoveVelocity();assert((v-Vector3.new(12,0,16)).Magnitude<.001)
print("LOCAL_DIRECTIONAL_MOVE_CLAMP_OK")
""","LOCAL_DIRECTIONAL_MOVE_CLAMP_OK");
var previous=(float[])root.Position.Clone();Step(10);if(Math.Abs(root.Position[0]-previous[0]-2.4)>.03||Math.Abs(root.Position[2]-previous[2]-3.2)>.03)throw new Exception("Clamped movement disagrees with reported intent.");
Run("""
local h=workspace.NPC.Humanoid;h:Move(Vector3.zero);assert(h.MoveDirection==Vector3.zero and h:GetMoveVelocity()==Vector3.zero)
print("LOCAL_DIRECTIONAL_MOVE_STOP_OK")
""","LOCAL_DIRECTIONAL_MOVE_STOP_OK");previous=(float[])root.Position.Clone();Step(10);if(!root.Position.SequenceEqual(previous))throw new Exception("Stop did not halt movement.");
var camera=scene.Workspace.Children.Single(n=>n.Type=="Camera");camera.Rotation=[0,90,0];runtime.SynchronizeExternalProperty(camera,"Rotation");
Run("""
local h=workspace.NPC.Humanoid;h:Move(Vector3.new(0,0,-1),true)
assert((h:GetMoveVelocity()-Vector3.new(-20,0,0)).Magnitude<.001)
print("LOCAL_DIRECTIONAL_MOVE_CAMERA_OK")
""","LOCAL_DIRECTIONAL_MOVE_CAMERA_OK");
runtime.SetLocalRenderedCameraPose(_=>(new Vector3(1,2,3),Vector3.UnitZ,Vector3.UnitY));
Run("""
local h=workspace.NPC.Humanoid;h:Move(Vector3.new(0,0,-1),true)
assert((h:GetMoveVelocity()-Vector3.new(0,0,20)).Magnitude<.001)
local cancel=0; h.MoveToFinished:Connect(function(reached) assert(not reached);cancel=cancel+1 end)
h:MoveTo(Vector3.new(100,5,100));assert(h:GetMoveVelocity().Magnitude>19)
h:Move(Vector3.new(1,0,0));assert(cancel==1 and h:GetMoveVelocity()==Vector3.new(20,0,0))
h:MoveTo(Vector3.new(-100,5,0));assert(h:GetMoveVelocity().X<0)
h:Move(Vector3.zero);assert(cancel==2 and h:GetMoveVelocity()==Vector3.zero)
print("LOCAL_DIRECTIONAL_MOVE_TARGET_OK")
""","LOCAL_DIRECTIONAL_MOVE_TARGET_OK");
Run("""
local h=workspace.NPC.Humanoid;h:Move(Vector3.new(1,0,0));assert(h:GetMoveVelocity().X==20)
print("LOCAL_DIRECTIONAL_MOVE_HOST_START")
""","LOCAL_DIRECTIONAL_MOVE_HOST_START");
runtime.SetLocalHumanoidMoveInput(h,root,new Vector3(0,0,0));root.Velocity=[0,0,0];runtime.SynchronizeExternalProperty(root,"Velocity");Step(1);
Run("""
local h=workspace.NPC.Humanoid;assert(h:GetMoveVelocity()==Vector3.zero)
h:Move(Vector3.new(1,0,0));h.Health=0
print("LOCAL_DIRECTIONAL_MOVE_LIFECYCLE_START")
""","LOCAL_DIRECTIONAL_MOVE_LIFECYCLE_START");
runtime.UpdateHumanoidDeaths();h.Health=100;runtime.SynchronizeExternalProperty(h,"Health");root.Velocity=[0,0,0];runtime.SynchronizeExternalProperty(root,"Velocity");Step(1);
Run("""
local h=workspace.NPC.Humanoid;assert(h:GetMoveVelocity()==Vector3.zero)
local detached=Instance.new("Humanoid");detached:Move(Vector3.new(1,0,0));assert(detached:GetMoveVelocity()==Vector3.zero)
detached:Destroy();assert(not pcall(function() detached:Move(Vector3.zero) end))
print("LOCAL_DIRECTIONAL_MOVE_LIFECYCLE_OK")
""","LOCAL_DIRECTIONAL_MOVE_LIFECYCLE_OK");
Console.WriteLine("LOCAL_DIRECTIONAL_MOVE_OK");Console.WriteLine("LOCAL_DIRECTIONAL_MOVE_CLAMP_OK");Console.WriteLine("LOCAL_DIRECTIONAL_MOVE_STOP_OK");Console.WriteLine("LOCAL_DIRECTIONAL_MOVE_CAMERA_OK");Console.WriteLine("LOCAL_DIRECTIONAL_MOVE_TARGET_OK");Console.WriteLine("LOCAL_DIRECTIONAL_MOVE_LIFECYCLE_OK");

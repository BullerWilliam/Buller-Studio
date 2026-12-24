using System.Numerics;
using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();scene.Workspace.Gravity=0;GameProjectStore.EnsureProject(scene);
(SceneNode Model,SceneNode Humanoid,SceneNode Root) Character(string name,float x,float speed)
{
    var model=new SceneNode{Type="Model",Name=name};var humanoid=new SceneNode{Type="Humanoid",Name="Humanoid",WalkSpeed=speed};var root=new SceneNode{Type="Part",Name="HumanoidRootPart",Position=[x,5,0],Size=[2,2,2],Anchored=false,CanCollide=false};
    model.Children.AddRange([humanoid,root]);scene.Workspace.Children.Add(model);return(model,humanoid,root);
}
var a=Character("First",0,10);var b=Character("Second",100,20);var c=Character("Third",200,8);
var first=new SceneNode{Type="Player",Name="LocalPlayer",Character=a.Model.Id};var second=new SceneNode{Type="Player",Name="Alice",Character=b.Model.Id};scene.Players.Children.AddRange([first,second]);
var logs=new List<string>();var runtime=new LuaXRuntime(scene,output:logs.Add);var physics=new PhysicsSimulationService(scene,node=>{runtime.SynchronizeExternalProperty(node,"Position");runtime.SynchronizeExternalProperty(node,"Rotation");runtime.SynchronizeExternalProperty(node,"Velocity");});
void Run(string source,string expected){var s=new GameScript{Source=source};scene.Scripts.Add(s);var prior=logs.Count;runtime.Run(s.Id);if(!logs.Skip(prior).Contains(expected))throw new Exception(string.Join(" | ",logs.Skip(prior)));}
void Step(int count){for(int i=0;i<count;i++){runtime.UpdateBeforePhysics(.02f);physics.Step(.02f);runtime.UpdateAfterPhysicsWithContacts(.02f);}}
Run("""
local a,b=game.Players.LocalPlayer,game.Players.Alice
assert(type(a.Move)=="function" and type(b.Move)=="function","Player Move missing")
local folder=Instance.new("Folder",a);folder.Name="Move";assert(type(a.Move)=="function")
a:Move(Vector3.new(.5,0,0));b:Move(Vector3.new(0,0,-1))
assert(a.Character.Humanoid:GetMoveVelocity()==Vector3.new(5,0,0))
assert(b.Character.Humanoid:GetMoveVelocity()==Vector3.new(0,0,-20))
assert(workspace.Third.Humanoid:GetMoveVelocity()==Vector3.zero)
assert(not pcall(function() a:Move({},false) end));assert(not pcall(function() a:Move(Vector3.one,"true") end));assert(not pcall(function() b:Move(Vector3.one,true) end))
assert(a.Character.Humanoid:GetMoveVelocity()==Vector3.new(5,0,0) and b.Character.Humanoid:GetMoveVelocity()==Vector3.new(0,0,-20))
print("LOCAL_PLAYER_MOVE_OK")
""","LOCAL_PLAYER_MOVE_OK");Step(20);
if(Math.Abs(a.Root.Position[0]-2)>.03||Math.Abs(b.Root.Position[2]+8)>.03||c.Root.Position[0]!=200)throw new Exception("Player moves did not independently move their actual characters.");
runtime.SetLocalRenderedCameraPose(_=>(new Vector3(1,2,3),Vector3.UnitZ,Vector3.UnitY));
Run("""
local p=game.Players.LocalPlayer;p:Move(Vector3.new(0,0,-1),true)
assert((p.Character.Humanoid:GetMoveVelocity()-Vector3.new(0,0,10)).Magnitude<.001)
print("LOCAL_PLAYER_MOVE_CAMERA_OK")
""","LOCAL_PLAYER_MOVE_CAMERA_OK");var az=a.Root.Position[2];Step(10);if(Math.Abs(a.Root.Position[2]-az-2)>.03)throw new Exception("Camera relative Player motion failed.");
Run("""
local p=game.Players.LocalPlayer;local b=game.Players.Alice
p.Character=workspace.Third
assert(workspace.First.Humanoid:GetMoveVelocity()==Vector3.zero)
p:Move(Vector3.new(1,0,0));assert(p.Character.Humanoid:GetMoveVelocity()==Vector3.new(8,0,0))
b:Move(Vector3.zero);assert(b.Character.Humanoid:GetMoveVelocity()==Vector3.zero)
print("LOCAL_PLAYER_MOVE_REASSIGN_OK")
""","LOCAL_PLAYER_MOVE_REASSIGN_OK");var ax=a.Root.Position[0];var bz=b.Root.Position[2];Step(10);if(a.Root.Position[0]!=ax||b.Root.Position[2]!=bz||Math.Abs(c.Root.Position[0]-201.6)>.03)throw new Exception("Old character or another player kept moving after reassignment.");
Run("""
local p=game.Players.LocalPlayer
p.Character.Humanoid:Move(Vector3.new(0,0,1));p.Character=nil;p:Move(Vector3.new(1,0,0))
assert(workspace.Third.Humanoid:GetMoveVelocity()==Vector3.new(0,0,8),"direct humanoid command must survive unrelated player reassignment")
p.Character=workspace.Third;p:Move(Vector3.new(1,0,0));assert(workspace.Third.Humanoid:GetMoveVelocity()==Vector3.new(8,0,0))
print("LOCAL_PLAYER_MOVE_OWNERSHIP_OK")
""","LOCAL_PLAYER_MOVE_OWNERSHIP_OK");
runtime.SetLocalHumanoidMoveInput(c.Humanoid,c.Root,Vector3.Zero);c.Root.Velocity=[0,0,0];runtime.SynchronizeExternalProperty(c.Root,"Velocity");
Run("""
local p=game.Players.LocalPlayer;assert(p.Character.Humanoid:GetMoveVelocity()==Vector3.zero)
p:Move(Vector3.new(1,0,0));p.Character.Humanoid.Health=0
print("LOCAL_PLAYER_MOVE_DEATH_STARTED")
""","LOCAL_PLAYER_MOVE_DEATH_STARTED");runtime.UpdateHumanoidDeaths();c.Humanoid.Health=100;runtime.SynchronizeExternalProperty(c.Humanoid,"Health");c.Root.Velocity=[0,0,0];runtime.SynchronizeExternalProperty(c.Root,"Velocity");
Run("""
local p=game.Players.LocalPlayer;assert(p.Character.Humanoid:GetMoveVelocity()==Vector3.zero)
p:Move(Vector3.new(1,0,0));p:Destroy();assert(not pcall(function() p:Move(Vector3.zero) end));assert(workspace.Third.Humanoid:GetMoveVelocity()==Vector3.zero)
print("LOCAL_PLAYER_MOVE_LIFECYCLE_OK")
""","LOCAL_PLAYER_MOVE_LIFECYCLE_OK");
foreach(var marker in new[]{"LOCAL_PLAYER_MOVE_OK","LOCAL_PLAYER_MOVE_CAMERA_OK","LOCAL_PLAYER_MOVE_REASSIGN_OK","LOCAL_PLAYER_MOVE_OWNERSHIP_OK","LOCAL_PLAYER_MOVE_LIFECYCLE_OK"})Console.WriteLine(marker);

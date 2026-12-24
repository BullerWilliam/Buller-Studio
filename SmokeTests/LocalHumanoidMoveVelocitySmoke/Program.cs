using BullerStudio.Models;
using BullerStudio.Services;
using System.Numerics;

var scene = new GameProject();
scene.Workspace.Gravity = 0;
scene.StarterPlayer.WalkSpeed=16;
var player = new SceneNode { Type="Player", Name="LocalPlayer" };
var character = new PlayerCharacterService(scene, player);
var npc = new SceneNode { Type="Model", Name="NPC" };
var h = new SceneNode { Type="Humanoid", Name="Humanoid", WalkSpeed=10 };
var root = new SceneNode { Type="Part", Name="HumanoidRootPart", Position=[100,2,100], Size=[2,2,2], Anchored=false };
npc.Children.AddRange([h,root]);
scene.Workspace.Children.Add(npc);
var chair = new SceneNode { Type="Seat", Name="Chair", Position=[0,0,0], Anchored=true, Size=[4,1,4] };
scene.Workspace.Children.Add(chair);
character.Humanoid.Children.Add(new SceneNode { Type="Folder", Name="GetMoveVelocity" });
var logs = new List<string>();
var runtime = new LuaXRuntime(scene, output: logs.Add);
var physics = new PhysicsSimulationService(scene, _ => {});
void Run(string source,string expected)
{
    var s = new GameScript { Source=source };
    scene.Scripts.Add(s);
    var prior=logs.Count;
    runtime.Run(s.Id);
    var actual=logs.Skip(prior).ToArray();
    if(!actual.SequenceEqual([expected,$"{s.Name} finished."])) throw new Exception(string.Join(" | ",actual));
}
Run("""
local h=workspace.PlayerCharacter.Humanoid
assert(type(h.GetMoveVelocity)=="function","GetMoveVelocity missing")
assert(h:GetMoveVelocity()==Vector3.zero)
local collision=h:FindFirstChild("GetMoveVelocity")
assert(collision.ClassName=="Folder")
collision:Destroy()
assert(type(h.GetMoveVelocity)=="function")
assert(workspace.NPC.Humanoid:GetMoveVelocity()==Vector3.zero)
assert(not pcall(function() h:GetMoveVelocity(1) end))
print("MOVE_INITIAL_OK")
""","MOVE_INITIAL_OK");
void Input(float yaw,float f,float st)
{
    var direction=character.ApplyInput(physics,yaw,f,st,false);
    runtime.SetLocalHumanoidMoveInput(character.Humanoid,character.Root,direction);
}
Input(0,.5f,0);
Run("""
local h=workspace.PlayerCharacter.Humanoid
assert(h:GetMoveVelocity()==Vector3.new(0,0,-8),"initial input "..tostring(h:GetMoveVelocity()).." speed "..h.WalkSpeed)
assert(typeof(h:GetMoveVelocity())=="Vector3")
h.WalkSpeed=10
assert(h:GetMoveVelocity()==Vector3.new(0,0,-5),"updated input "..tostring(h:GetMoveVelocity()).." speed "..h.WalkSpeed)
print("MOVE_INPUT_OK")
""","MOVE_INPUT_OK");
character.Root.Velocity=[0,5,0];
runtime.SynchronizeExternalProperty(character.Root,"Velocity");
Run("""
local h=workspace.PlayerCharacter.Humanoid
assert(h:GetMoveVelocity()==Vector3.new(0,0,-5),"updated input "..tostring(h:GetMoveVelocity()).." speed "..h.WalkSpeed)
assert(workspace.PlayerCharacter.HumanoidRootPart.Velocity==Vector3.new(0,5,0))
print("MOVE_PHYSICAL_INDEPENDENCE_OK")
""","MOVE_PHYSICAL_INDEPENDENCE_OK");
Input(90,1,1);
Run("""
local h=workspace.PlayerCharacter.Humanoid
local v=h:GetMoveVelocity()
assert(math.abs(v.X+7.0710678)<.001 and math.abs(v.Z+7.0710678)<.001 and v.Y==0)
print("MOVE_DIAGONAL_OK")
""","MOVE_DIAGONAL_OK");
Input(0,0,0);
Run("""
local h=workspace.PlayerCharacter.Humanoid
assert(h:GetMoveVelocity()==Vector3.zero)
local n=workspace.NPC.Humanoid
n:MoveTo(Vector3.new(103,1,104))
assert(n:GetMoveVelocity()==Vector3.new(6,0,8))
print("MOVE_TARGET_OK")
""","MOVE_TARGET_OK");
runtime.UpdateBeforePhysics(.02f);
if(Math.Abs(root.Velocity[0]-6)>.001 || Math.Abs(root.Velocity[2]-8)>.001) throw new Exception("existing movement disagrees with reported intent");
root.Position=[103,2,104];
runtime.SynchronizeExternalProperty(root,"Position");
runtime.UpdateBeforePhysics(.02f);
Run("""
assert(workspace.NPC.Humanoid:GetMoveVelocity()==Vector3.zero)
print("MOVE_TARGET_COMPLETE_OK")
""","MOVE_TARGET_COMPLETE_OK");
Run("""
local n=workspace.NPC.Humanoid
n:MoveTo(Vector3.new(200,1,200))
assert(n:GetMoveVelocity().Magnitude>9.9)
print("MOVE_TIMEOUT_STARTED")
""","MOVE_TIMEOUT_STARTED");
for(var i=0;i<32;i++) runtime.UpdateBeforePhysics(.25f);
Run("""
assert(workspace.NPC.Humanoid:GetMoveVelocity()==Vector3.zero)
print("MOVE_TIMEOUT_OK")
""","MOVE_TIMEOUT_OK");
Input(0,1,0);
var seatInteraction=new SeatInteractionService(scene,character.Humanoid,character.Root);
foreach(var node in seatInteraction.Sit(chair,character.Humanoid)) runtime.SynchronizeExternalProperty(node,node==chair?"Occupant":"Position");
if(!seatInteraction.IsSeated || chair.Occupant!=character.Humanoid.Id) throw new Exception("real seating failed");
runtime.UpdateAfterPhysicsWithContacts(.02f);
Run("""
assert(workspace.PlayerCharacter.Humanoid:GetMoveVelocity()==Vector3.zero)
print("MOVE_SEATED_OK")
""","MOVE_SEATED_OK");
foreach(var node in seatInteraction.BeforePhysics(true)) runtime.SynchronizeExternalProperty(node,node==chair?"Occupant":"Position");
runtime.UpdateAfterPhysicsWithContacts(.02f);
Run("""
assert(workspace.PlayerCharacter.Humanoid:GetMoveVelocity()==Vector3.zero)
print("MOVE_UNSEATED_OK")
""","MOVE_UNSEATED_OK");
Input(0,1,0);
character.Humanoid.Health=0;
runtime.UpdateHumanoidDeaths();
character.Respawn();
Run("""
assert(workspace.PlayerCharacter.Humanoid:GetMoveVelocity()==Vector3.zero)
local h=Instance.new("Humanoid")
assert(h:GetMoveVelocity()==Vector3.zero)
h:Destroy()
assert(not pcall(function() h:GetMoveVelocity() end))
print("MOVE_LIFECYCLE_OK")
""","MOVE_LIFECYCLE_OK");
Input(0,1,0);
scene.Workspace.Children.Remove(character.Model);
runtime.UpdateAfterPhysicsWithContacts(.02f);
scene.Workspace.Children.Add(character.Model);
runtime.UpdateAfterPhysicsWithContacts(.02f);
Run("""
assert(workspace.PlayerCharacter.Humanoid:GetMoveVelocity()==Vector3.zero)
print("MOVE_REATTACH_OK")
""","MOVE_REATTACH_OK");
Console.WriteLine("LOCAL_HUMANOID_MOVE_VELOCITY_OK");

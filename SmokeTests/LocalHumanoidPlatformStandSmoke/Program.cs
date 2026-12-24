using System.Numerics;
using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();scene.Workspace.Gravity=40;GameProjectStore.EnsureProject(scene);
var floor=new SceneNode{Type="Part",Name="Floor",Position=[0,-.5f,0],Size=[100,1,100],Anchored=true};
var model=new SceneNode{Type="Model",Name="NPC"};var h=new SceneNode{Type="Humanoid",Name="Humanoid",WalkSpeed=10,JumpPower=30};var root=new SceneNode{Type="Part",Name="HumanoidRootPart",Position=[0,1.01f,0],Size=[2,2,2],Anchored=false};model.Children.AddRange([h,root]);scene.Workspace.Children.AddRange([floor,model]);
var logs=new List<string>();var runtime=new LuaXRuntime(scene,output:logs.Add);var physics=new PhysicsSimulationService(scene,node=>{runtime.SynchronizeExternalProperty(node,"Position");runtime.SynchronizeExternalProperty(node,"Rotation");runtime.SynchronizeExternalProperty(node,"Velocity");});
void Run(string source,string expected)
{
    var s=new GameScript{Source=source};scene.Scripts.Add(s);var prior=logs.Count;runtime.Run(s.Id);
    if(!logs.Skip(prior).Contains(expected))throw new Exception(string.Join(" | ",logs.Skip(prior)));
}
void Step(int count){for(int i=0;i<count;i++){runtime.UpdateBeforePhysics(.02f);physics.Step(.02f);runtime.UpdateAfterPhysicsWithContacts(.02f);}}
Run("""
local h=workspace.NPC.Humanoid
assert(h.PlatformStand==false,"PlatformStand missing")
assert(typeof(h.PlatformStanding)=="RBXScriptSignal")
h.PlatformStanding:Connect(function(active) print("PLATFORM_EVENT",active) end)
h:Move(Vector3.new(1,0,0));assert(h:GetMoveVelocity().X==10)
print("PLATFORM_MOVE_READY")
""","PLATFORM_MOVE_READY");
Step(10);if(root.Position[0]<1.8f)throw new Exception("Initial NPC movement failed.");
Run("""
local h=workspace.NPC.Humanoid
local props=0;h:GetPropertyChangedSignal("PlatformStand"):Connect(function() props=props+1 end)
h.PlatformStand=true;assert(h:GetProperty("PlatformStand")==true and h:GetState()==Enum.HumanoidStateType.PlatformStanding)
h.PlatformStand=true;assert(props==1)
assert(h:GetMoveVelocity()==Vector3.zero and h.MoveDirection==Vector3.zero)
h:Move(Vector3.new(0,0,1));h:MoveTo(Vector3.new(100,100,100));h.Jump=true
assert(h:GetMoveVelocity()==Vector3.zero)
h:ChangeState(Enum.HumanoidStateType.Jumping);assert(h.PlatformStand)
assert(not pcall(function() h.PlatformStand="yes" end))
print("PLATFORM_MOVE_BLOCKED")
""","PLATFORM_MOVE_BLOCKED");
var before=(float[])root.Position.Clone();Step(10);
if(Math.Abs(root.Position[0]-before[0])>.03f||Math.Abs(root.Position[2]-before[2])>.03f||root.Velocity[1]>.05f||h.Jump)throw new Exception("Disabled controller moved or jumped.");
if(logs.Count(x=>x=="PLATFORM_EVENT\ttrue")!=1)throw new Exception(string.Join(" | ",logs));
root.Position=[before[0],8,0];root.Velocity=[3,0,0];runtime.SynchronizeExternalProperty(root,"Position");runtime.SynchronizeExternalProperty(root,"Velocity");Step(10);
if(root.Position[0]<before[0]+.5f||root.Position[1]>=7.9f||root.Velocity[1]>=0)throw new Exception("PlatformStand suppressed actual external motion or gravity.");
Run("""
local h=workspace.NPC.Humanoid
assert(h:GetState()==Enum.HumanoidStateType.PlatformStanding and h:GetMoveVelocity()==Vector3.zero and h.MoveDirection==Vector3.zero)
h.Jump=true;h:SetProperty("PlatformStand",false)
assert(not h.PlatformStand and not h.Jump)
h:MoveTo(Vector3.new(20,1,0));assert(h:GetMoveVelocity().Magnitude>9)
local cancels=0;h.MoveToFinished:Connect(function(reached) assert(not reached);cancels=cancels+1 end)
h.PlatformStand=true;assert(cancels==1 and h:GetMoveVelocity()==Vector3.zero);h.PlatformStand=true;assert(cancels==1)
h.PlatformStand=false
assert(h:GetMoveVelocity()==Vector3.zero)
h:Move(Vector3.new(-1,0,0));assert(h:GetMoveVelocity().X==-10)
print("PLATFORM_REENABLE_OK")
""","PLATFORM_REENABLE_OK");
Step(1);if(logs.Count(x=>x=="PLATFORM_EVENT\tfalse")!=1)throw new Exception(string.Join(" | ",logs));
root.Position=[0,1.01f,0];root.Velocity=[0,0,0];runtime.SynchronizeExternalProperty(root,"Position");runtime.SynchronizeExternalProperty(root,"Velocity");
Run("""
local h=workspace.NPC.Humanoid;h:Move(Vector3.zero);h:ChangeState(Enum.HumanoidStateType.Jumping)
assert(h.Jump and h:GetState()==Enum.HumanoidStateType.Jumping)
print("PLATFORM_RELEASE_JUMP_READY")
""","PLATFORM_RELEASE_JUMP_READY");
Step(1);if(root.Velocity[1]<20||h.Jump)throw new Exception("Jump state did not produce actual upward motion after unlocking.");

Run("""
local h=workspace.NPC.Humanoid;h.PlatformStand=true
local clone=h:Clone();assert(clone.PlatformStand);clone.PlatformStand=false;assert(h.PlatformStand);local c=clone.PlatformStanding:Connect(function() error("detached event") end);clone:Destroy();assert(not c.Connected)
local named=Instance.new("Folder",h);named.Name="PlatformStanding";assert(typeof(h.PlatformStanding)=="RBXScriptSignal")
print("PLATFORM_CLONE_OK")
""","PLATFORM_CLONE_OK");
var restored=JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(scene,GameProjectStore.JsonOptions),GameProjectStore.JsonOptions)!;GameProjectStore.EnsureProject(restored);restored.Scripts.Clear();
var loose=restored.Workspace.Children.Single(n=>n.Name=="NPC").Children.Single(n=>n.Type=="Humanoid");
var read=new GameScript{Source="""
local h=workspace.NPC.Humanoid;assert(h.PlatformStand and h:GetState()==Enum.HumanoidStateType.PlatformStanding)
h:Move(Vector3.new(1,0,0));assert(h:GetMoveVelocity()==Vector3.zero)
h.PlatformStand=false;assert(not h.PlatformStand)
print("PLATFORM_RELOAD_OK")
"""};restored.Scripts.Add(read);logs.Clear();new LuaXRuntime(restored,output:logs.Add).Run(read.Id);
if(!logs.Contains("PLATFORM_RELOAD_OK")||loose.PlatformStand)throw new Exception(string.Join(" | ",logs));
Console.WriteLine("LOCAL_HUMANOID_PLATFORM_STAND_OK");Console.WriteLine("LOCAL_HUMANOID_PLATFORM_STAND_RELOAD_OK");
var hostScene=new GameProject();GameProjectStore.EnsureProject(hostScene);hostScene.Workspace.Gravity=40;
var player=new SceneNode{Type="Player",Name="Host"};hostScene.Players.Children.Add(player);var character=new PlayerCharacterService(hostScene,player);
var seat=new SceneNode{Type="Seat",Name="Seat",Position=[0,1,0],Size=[4,2,4],Anchored=true};hostScene.Workspace.Children.Add(seat);
var hostPhysics=new PhysicsSimulationService(hostScene,_=>{});
var seats=new SeatInteractionService(hostScene,character);
if(seats.Sit(seat,character.Humanoid).Count==0)throw new Exception("Host initial seating failed.");
character.Humanoid.PlatformStand=true;
seats.BeforePhysics(false);
if(seats.IsSeated||character.Root.Anchored||seat.Occupant.Length!=0||seats.Sit(seat,character.Humanoid).Count!=0||seats.AfterPhysics().Count!=0)
    throw new Exception("PlatformStand did not release and block seats.");
character.Root.Velocity=[3,-2,4];character.Humanoid.Jump=true;
if(character.ApplyInput(hostPhysics,0,1,1,true)!=Vector3.Zero||!character.Root.Velocity.SequenceEqual(new float[]{3,-2,4})||character.Humanoid.Jump)
    throw new Exception("Host controls moved or jumped in PlatformStand, or suppressed externally applied velocity.");
character.Humanoid.PlatformStand=false;
if(character.ApplyInput(hostPhysics,0,1,0,false).Length()<.9f||character.Root.Velocity[2]>=0)throw new Exception("Host control did not resume.");
Console.WriteLine("LOCAL_HUMANOID_PLATFORM_STAND_HOST_OK");

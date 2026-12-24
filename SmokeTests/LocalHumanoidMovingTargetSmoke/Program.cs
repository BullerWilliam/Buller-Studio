using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();scene.Workspace.Gravity=0;GameProjectStore.EnsureProject(scene);
var model=new SceneNode{Type="Model",Name="NPC"};var h=new SceneNode{Type="Humanoid",Name="Humanoid",WalkSpeed=10};var root=new SceneNode{Type="Part",Name="HumanoidRootPart",Position=[0,5,0],Size=[2,2,2],Anchored=false};model.Children.AddRange([h,root]);scene.Workspace.Children.Add(model);
var target=new SceneNode{Type="Part",Name="MovingGoal",Position=[20,5,0],Size=[1,1,1],Anchored=true,CanCollide=false};scene.Workspace.Children.Add(target);
var logs=new List<string>();var runtime=new LuaXRuntime(scene,output:logs.Add);var physics=new PhysicsSimulationService(scene,node=>{runtime.SynchronizeExternalProperty(node,"Position");runtime.SynchronizeExternalProperty(node,"Rotation");runtime.SynchronizeExternalProperty(node,"Velocity");});
void Run(string source,string expected){var s=new GameScript{Source=source};scene.Scripts.Add(s);var prior=logs.Count;runtime.Run(s.Id);if(!logs.Skip(prior).Contains(expected))throw new Exception(string.Join(" | ",logs.Skip(prior)));}
void Step(int count){for(int i=0;i<count;i++){runtime.UpdateBeforePhysics(.02f);physics.Step(.02f);runtime.UpdateAfterPhysicsWithContacts(.02f);}}
Run("""
local h=workspace.NPC.Humanoid;local p=workspace.MovingGoal
assert(h.WalkToPoint==Vector3.zero and h.WalkToPart==nil,"moving-target properties missing")
assert(h:GetMoveVelocity()==Vector3.zero)
h.WalkToPoint=Vector3.new(10,4,10);h.WalkToPart=p;assert(h:GetMoveVelocity()==Vector3.zero and h.WalkToPart==p)
local changedPoint,changedPart=0,0
h:GetPropertyChangedSignal("WalkToPoint"):Connect(function() changedPoint=changedPoint+1 end)
h:GetPropertyChangedSignal("WalkToPart"):Connect(function() changedPart=changedPart+1 end)
h:MoveTo(Vector3.new(22,4,0),p)
assert(h.WalkToPoint==Vector3.new(22,4,0) and h.WalkToPart==p and h:GetProperty("WalkToPoint")==h.WalkToPoint)
assert(changedPoint==1 and changedPart==0 and h:GetMoveVelocity()==Vector3.new(10,0,0))
h:MoveTo(Vector3.new(22,4,0),p);assert(changedPoint==1 and changedPart==0)
assert(not pcall(function() h:MoveTo(Vector3.zero,workspace.NPC) end)); assert(h.WalkToPart==p and h:GetMoveVelocity()==Vector3.new(10,0,0))
print("LOCAL_MOVING_TARGET_OK")
""","LOCAL_MOVING_TARGET_OK");
Step(10);if(Math.Abs(root.Position[0]-2)>.03)throw new Exception("Initial static direction did not move.");
var previous=(float[])root.Position.Clone();Run("""
local h=workspace.NPC.Humanoid;local p=workspace.MovingGoal;p.CFrame=CFrame.new(0,5,20)*CFrame.Angles(0,math.pi/2,0)
local goal=p.CFrame:PointToWorldSpace(Vector3.new(2,-1,0));local delta=goal-workspace.NPC.HumanoidRootPart.Position
local expected=Vector3.new(delta.X,0,delta.Z).Unit*10
assert((h:GetMoveVelocity()-expected).Magnitude<.001 and h.WalkToPoint==Vector3.new(22,4,0))
print("LOCAL_MOVING_TARGET_ROTATE_OK")
""","LOCAL_MOVING_TARGET_ROTATE_OK");Step(15);if(root.Position[2]-previous[2]<2.8||root.Position[0]>=previous[0])throw new Exception("Actual chase did not follow rotated and translated part.");
Run("""
local h=workspace.NPC.Humanoid;local goal=workspace.MovingGoal;local cancel=0;local reached=0
h.MoveToFinished:Connect(function(done) if done then reached=reached+1 else cancel=cancel+1 end end)
h:SetProperty("WalkToPoint",Vector3.new(1,2,3));assert(cancel==1 and h:GetMoveVelocity()==Vector3.zero)
h:SetProperty("WalkToPart",nil);assert(h.WalkToPart==nil and cancel==1)
h:MoveTo(Vector3.new(0,4,100),goal);goal.Parent=nil
assert(h:GetMoveVelocity()==Vector3.zero)
print("LOCAL_MOVING_TARGET_DETACH_PENDING_OK")
""","LOCAL_MOVING_TARGET_DETACH_PENDING_OK");Step(1);
Run("""
local h=workspace.NPC.Humanoid;assert(h.WalkToPart==nil and h:GetMoveVelocity()==Vector3.zero)
local p=Instance.new("Part",workspace);p.Name="DestroyGoal";p.Position=Vector3.new(100,4,0);p.Anchored=true
local cancelled=0;h.MoveToFinished:Connect(function(done) if not done then cancelled=cancelled+1 end end)
h:MoveTo(p.Position,p);p:Destroy();assert(h.WalkToPart==nil and h:GetMoveVelocity()==Vector3.zero and cancelled==1)
h:MoveTo(Vector3.new(100,4,0));h:Move(Vector3.zero);assert(cancelled==2)
local follow=Instance.new("Part",workspace);follow.Name="FinalGoal";follow.Anchored=true;follow.CanCollide=false;follow.Position=Vector3.new(100,4,0)
h:MoveTo(follow.Position,follow);print("LOCAL_MOVING_TARGET_LIFECYCLE_OK")
""","LOCAL_MOVING_TARGET_LIFECYCLE_OK");
Step(410);Run("""
local h=workspace.NPC.Humanoid;assert(h:GetMoveVelocity()==Vector3.zero and h.WalkToPart==workspace.FinalGoal)
print("LOCAL_MOVING_TARGET_TIMEOUT_OK")
""","LOCAL_MOVING_TARGET_TIMEOUT_OK");
var restored=JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(scene,GameProjectStore.JsonOptions),GameProjectStore.JsonOptions)!;GameProjectStore.EnsureProject(restored);restored.Scripts.Clear();var reload=new GameScript{Source="""
local h=workspace.NPC.Humanoid;assert(h.WalkToPoint==Vector3.zero and h.WalkToPart==nil and h:GetMoveVelocity()==Vector3.zero)
print("LOCAL_MOVING_TARGET_TRANSIENT_OK")
"""};restored.Scripts.Add(reload);logs.Clear();new LuaXRuntime(restored,output:logs.Add).Run(reload.Id);if(!logs.Contains("LOCAL_MOVING_TARGET_TRANSIENT_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
foreach(var marker in new[]{"LOCAL_MOVING_TARGET_OK","LOCAL_MOVING_TARGET_ROTATE_OK","LOCAL_MOVING_TARGET_LIFECYCLE_OK","LOCAL_MOVING_TARGET_TIMEOUT_OK","LOCAL_MOVING_TARGET_TRANSIENT_OK"})Console.WriteLine(marker);

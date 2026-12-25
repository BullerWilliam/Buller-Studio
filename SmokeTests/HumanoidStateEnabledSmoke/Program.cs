using BullerStudio.Models;
using BullerStudio.Services;
using System.Numerics;
var project=new GameProject();GameProjectStore.EnsureProject(project);project.Workspace.Gravity=40;
var floor=new SceneNode{Type="Part",Name="Floor",Position=[0,-.5f,0],Size=[100,1,100],Anchored=true};
var model=new SceneNode{Type="Model",Name="StateModel"};
var humanoid=new SceneNode{Type="Humanoid",Name="Humanoid"};
var root=new SceneNode{Type="Part",Name="HumanoidRootPart",Position=[0,1.01f,0],Size=[2,2,2],Anchored=false};
model.Children.AddRange([humanoid,root]);project.Workspace.Children.AddRange([floor,model]);
var project2=new SceneNode{Type="Humanoid",Name="OtherHumanoid"};model.Children.Add(project2);
var logs=new List<string>();var runtime=new LuaXRuntime(project,output:logs.Add);var physics=new PhysicsSimulationService(project,n=>{runtime.SynchronizeExternalProperty(n,"Position");runtime.SynchronizeExternalProperty(n,"Velocity");runtime.SynchronizeExternalProperty(n,"Rotation");});
const string source="""
local h=workspace.StateModel.Humanoid
local other=workspace.StateModel.OtherHumanoid
local jumping=Enum.HumanoidStateType.Jumping
assert(h:GetStateEnabled(jumping)==true and other:GetStateEnabled(jumping)==true,'default state enablement')
local calls=0;local payload=''
local conn=h.StateEnabledChanged:Connect(function(state,enabled) calls=calls+1; payload=state..':'..tostring(enabled) end)
h:SetStateEnabled(jumping,false); task.wait()
assert(h:GetStateEnabled(jumping)==false and other:GetStateEnabled(jumping)==true,'per-Humanoid state isolation')
assert(calls==1 and payload=='Jumping:false','disable event payload')
h:SetStateEnabled(jumping,false); task.wait(); assert(calls==1,'repeated no-op is silent')
h.Jump=true; assert(not h.Jump,'disabled Jump property rejected')
h:ChangeState(jumping); assert(not h.Jump,'disabled explicit ChangeState rejected')
task.wait(); assert(not h.Jump,'disabled jump remains blocked after frame')
h:SetStateEnabled(jumping,true); task.wait(); assert(calls==2 and payload=='Jumping:true','enable event payload')
conn:Disconnect(); h:SetStateEnabled(jumping,false); task.wait(); assert(calls==2,'disconnected listener is silent')
other:SetStateEnabled(Enum.HumanoidStateType.Seated,false)
h:SetStateEnabled(Enum.HumanoidStateType.Seated,false)
h:ChangeState(Enum.HumanoidStateType.Seated); task.wait(); assert(h:GetState()~='Seated','disabled Seated transition after frame')
h:SetStateEnabled(jumping,true)
assert(h:GetStateEnabled()==nil,'get arity rejected')
h:SetStateEnabled(jumping,1); assert(h:GetStateEnabled(jumping)==true,'enabled type rejected')
h:SetStateEnabled(jumping); assert(h:GetStateEnabled(jumping)==true,'set arity rejected')
h:ChangeState(jumping,Enum.HumanoidStateType.Seated); assert(not h.Jump,'ChangeState extra argument rejected')
print('HUMANOID_STATE_ENABLED_OK')
""";
var script=new GameScript{Source=source};project.Scripts.Add(script);runtime.Run(script.Id);for(var i=0;i<6;i++)runtime.Update(.02f);if(!logs.Contains("HUMANOID_STATE_ENABLED_OK"))throw new Exception(string.Join("\n",logs));
if(root.Velocity[1] > .1f)throw new Exception("disabled jump produced physical upward velocity");
var enable=new GameScript{Source="local h=workspace.StateModel.Humanoid; h:SetStateEnabled(Enum.HumanoidStateType.Jumping,true); h.Jump=true; print('JUMP_ENABLED_READY')"};project.Scripts.Add(enable);runtime.Run(enable.Id);for(var i=0;i<1;i++){runtime.UpdateBeforePhysics(.02f);physics.Step(.02f);runtime.UpdateAfterPhysicsWithContacts(.02f);}if(root.Velocity[1]<5)throw new Exception($"enabled jump did not produce actual upward motion: v={root.Velocity[1]} y={root.Position[1]} jump={humanoid.Jump}");if(!logs.Contains("JUMP_ENABLED_READY"))throw new Exception(string.Join("\n",logs));
for(var i=0;i<240 && (root.Position[1] > 1.08f || Math.Abs(root.Velocity[1]) > .1f);i++){runtime.UpdateBeforePhysics(.02f);physics.Step(.02f);runtime.UpdateAfterPhysicsWithContacts(.02f);}
if(root.Position[1] > 1.12f || Math.Abs(root.Velocity[1]) > .1f)throw new Exception($"jump did not re-ground: y={root.Position[1]} v={root.Velocity[1]}");
root.Position=[0,1.01f,0];root.Velocity=[0,0,0];runtime.SynchronizeExternalProperty(root,"Position");runtime.SynchronizeExternalProperty(root,"Velocity");
var cycle=new GameScript{Source="""local h=workspace.StateModel.Humanoid; local j=Enum.HumanoidStateType.Jumping; h:SetStateEnabled(j,false); h.Jump='invalid'; assert(h.Jump==false,'invalid direct write must not shadow Jump'); h:SetProperty('Jump',1); assert(h.Jump==false,'invalid SetProperty must not shadow Jump'); h:SetStateEnabled(j,true); h.Jump=true; assert(h.Jump==true,'enabled cycle did not accept jump'); print('HUMANOID_JUMP_CYCLE_READY')"""};project.Scripts.Add(cycle);runtime.Run(cycle.Id);runtime.UpdateBeforePhysics(.02f);physics.Step(.02f);runtime.UpdateAfterPhysicsWithContacts(.02f);if(root.Velocity[1]<5)throw new Exception($"enabled cycle jump failed: v={root.Velocity[1]} y={root.Position[1]} jump={humanoid.Jump}");
var disabledAgain=new GameScript{Source="local h=workspace.StateModel.Humanoid; h:SetStateEnabled(Enum.HumanoidStateType.Jumping,false); assert(h.Jump==false,'consumed jump remains shadowed'); h.Jump=true; assert(h.Jump==false,'disabled after real jump accepted direct write'); h:SetProperty('Jump',true); assert(h.Jump==false,'disabled SetProperty accepted jump'); print('HUMANOID_JUMP_VIRTUAL_CYCLE_OK')"};project.Scripts.Add(disabledAgain);runtime.Run(disabledAgain.Id);runtime.Update(.02f);if(!logs.Contains("HUMANOID_JUMP_CYCLE_READY")||!logs.Contains("HUMANOID_JUMP_VIRTUAL_CYCLE_OK"))throw new Exception(string.Join("\n",logs));
var remove=new GameScript{Source="local h=workspace.StateModel.Humanoid; h:Destroy(); local n=Instance.new('Humanoid',workspace.StateModel); n.Name='Humanoid'; assert(n:GetStateEnabled(Enum.HumanoidStateType.Jumping)==true); print('HUMANOID_STATE_DESTROY_RECREATE_OK')"};project.Scripts.Add(remove);runtime.Run(remove.Id);runtime.Update(.02f);if(!logs.Contains("HUMANOID_STATE_DESTROY_RECREATE_OK"))throw new Exception(string.Join("\n",logs));
var reset=new GameScript{Source="local h=workspace.StateModel.OtherHumanoid; assert(h:GetStateEnabled(Enum.HumanoidStateType.Seated)==true); print('HUMANOID_STATE_NEW_RUNTIME_OK')"};project.Scripts.Clear();project.Scripts.Add(reset);runtime.RunAll();runtime.Update(.02f);if(!logs.Contains("HUMANOID_STATE_NEW_RUNTIME_OK"))throw new Exception(string.Join("\n",logs));
var resetLogs=new List<string>();new LuaXRuntime(project,output:resetLogs.Add).Run(reset.Id);if(!resetLogs.Contains("HUMANOID_STATE_NEW_RUNTIME_OK"))throw new Exception(string.Join("\n",resetLogs));
Console.WriteLine("HUMANOID_STATE_ENABLED_OK");Console.WriteLine("HUMANOID_STATE_ENABLED_PHYSICS_OK");Console.WriteLine("HUMANOID_STATE_ENABLED_LIFECYCLE_OK");Console.WriteLine("HUMANOID_STATE_RUNALL_RESET_OK");Console.WriteLine("HUMANOID_STATE_NEW_RUNTIME_OK");Console.WriteLine("HUMANOID_JUMP_VIRTUAL_CYCLE_OK");

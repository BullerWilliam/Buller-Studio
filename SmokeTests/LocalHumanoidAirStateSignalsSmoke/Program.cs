using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
scene.Workspace.Gravity=40;
var floor=new SceneNode { Type="Part", Name="Floor", Position=[0,-.5f,0], Size=[100,1,100], Anchored=true };
var model=new SceneNode { Type="Model", Name="Character" };
var h=new SceneNode { Type="Humanoid", Name="Humanoid", Health=100, MaxHealth=100, UseJumpPower=true, JumpPower=40 };
var root=new SceneNode { Type="Part", Name="HumanoidRootPart", Position=[0,1.01f,0], Size=[2,2,2], Anchored=false };
h.Children.Add(new SceneNode { Type="Folder", Name="Jumping" });
model.Children.AddRange([h,root]);
var airborneModel=new SceneNode { Type="Model", Name="AlreadyAirborne" };
var airborneH=new SceneNode { Type="Humanoid", Name="Humanoid", Health=100 };
var airborneRoot=new SceneNode { Type="Part", Name="HumanoidRootPart", Position=[20,25,0], Size=[2,2,2], Anchored=false, Velocity=[0,-3,0] };
airborneModel.Children.AddRange([airborneH,airborneRoot]);
scene.Workspace.Children.AddRange([floor,model,airborneModel]);
var script=new GameScript { Source="""
    local h=workspace.Character.Humanoid
    local jumping,falling=h.Jumping,h.FreeFalling
    assert(typeof(jumping)=="RBXScriptSignal","Jumping missing")
    assert(typeof(falling)=="RBXScriptSignal","FreeFalling missing")
    assert(h:FindFirstChild("Jumping").ClassName=="Folder")
    local other
    local j=jumping:Connect(function(...)
        assert(select("#",...)==1 and type(...)=="boolean")
        if other then other:Disconnect() end
        print("JUMP",...)
    end)
    other=jumping:Connect(function() error("stale listener") end)
    local f=falling:Connect(function(...)
        assert(select("#",...)==1 and type(...)=="boolean")
        print("FALL",...)
    end)
    local s=h.StateChanged:Connect(function(old,new) print("STATE",old,new) end)
    assert(typeof(j)=="RBXScriptConnection" and j.Connected and f.Connected)
    workspace.AlreadyAirborne.Humanoid.FreeFalling:Connect(function() error("synthetic initial airborne signal") end)
    local detached=Instance.new("Humanoid")
    detached.Jumping:Connect(function() error("detached jumping signal") end)
    detached.FreeFalling:Connect(function() error("detached falling signal") end)
    detached.Jump=true
    print("READY")
    task.wait(2)
    h:Destroy()
    assert(not j.Connected and not f.Connected and not s.Connected and not other.Connected)
    assert(jumping:Connect(function() error("destroyed jump") end)==nil)
    assert(falling:Connect(function() error("destroyed fall") end)==nil)
    detached:Destroy()
    print("AIR_STATE_CLEANUP")
    """ };
scene.Scripts.Add(script);
var logs=new List<string>();
var runtime=new LuaXRuntime(scene, output: logs.Add);
runtime.Run(script.Id);
if (!logs.SequenceEqual(["READY"])) throw new Exception(string.Join(" | ",logs));
var physics=new PhysicsSimulationService(scene,node =>
{
    runtime.SynchronizeExternalProperty(node,"Position");
    runtime.SynchronizeExternalProperty(node,"Velocity");
});
void Finish() => runtime.UpdateAfterPhysicsWithContacts(.02f);
void Frame()
{
    runtime.UpdateBeforePhysics(.02f);
    physics.Step(.02f);
    Finish();
}
void Velocity(float y)
{
    root.Velocity=[0,y,0];
    runtime.SynchronizeExternalProperty(root,"Velocity");
}
void Ground()
{
    root.Position=[0,1.01f,0];
    runtime.SynchronizeExternalProperty(root,"Position");
    Velocity(0);
}
Finish();
h.Jump=true;
runtime.SynchronizeExternalProperty(h,"Jump");
Frame();
if (h.Jump || root.Velocity[1]<=0) throw new Exception($"Jump request was not consumed with upward velocity. Jump={h.Jump}, vy={root.Velocity[1]}; " + string.Join(" | ",logs));
root.Position=[0,5,0];
runtime.SynchronizeExternalProperty(root,"Position");
Frame();
Velocity(-3); Frame(); Frame();
Ground(); Finish(); Finish();
runtime.SetSimulationPaused(true);
Velocity(3); Finish();
runtime.SetSimulationPaused(false);
Frame(); Frame();
h.Health=0;
runtime.SynchronizeExternalProperty(h,"Health");
runtime.UpdateHumanoidDeaths();
Finish(); Finish();
for (var i=0;i<10;i++) runtime.Update(.25f);
var expected=new[]{
    "READY",
    "STATE\tRunning\tJumping","JUMP\ttrue",
    "STATE\tJumping\tFreefall","JUMP\tfalse","FALL\ttrue",
    "STATE\tFreefall\tLanded","FALL\tfalse",
    "STATE\tLanded\tRunning",
    "STATE\tRunning\tJumping","JUMP\ttrue",
    "STATE\tJumping\tDead","JUMP\tfalse",
    "AIR_STATE_CLEANUP",$"{script.Name} finished."
};
if(!logs.SequenceEqual(expected)) throw new Exception(string.Join(" | ",logs));
var lifecycleScene=new GameProject();
lifecycleScene.Workspace.Gravity=0;
var lifecycleFloor=new SceneNode { Type="Part", Name="Floor", Position=[0,-.5f,0], Size=[100,1,100], Anchored=true };
var lifecycleModel=new SceneNode { Type="Model", Name="Character" };
var lifecycleH=new SceneNode { Type="Humanoid", Name="Humanoid", Health=100 };
var lifecycleRoot=new SceneNode { Type="Part", Name="HumanoidRootPart", Position=[0,1.01f,0], Size=[2,2,2], Anchored=false };
lifecycleModel.Children.AddRange([lifecycleH,lifecycleRoot]);
lifecycleScene.Workspace.Children.AddRange([lifecycleFloor,lifecycleModel]);
var stateNode=new SceneNode { Type="ModuleScript", Name="AirState" };
lifecycleScene.ReplicatedStorage.Children.Add(stateNode);
lifecycleScene.Scripts.Add(new GameScript { Id=stateNode.Id, Name=stateNode.Name, Source="return {}" });
var observerNode=new SceneNode { Type="Script", Name="AirObserver" };
lifecycleScene.ServerScriptService.Children.Add(observerNode);
var observer=new GameScript { Id=observerNode.Id, Name=observerNode.Name, Source="""
    local s=require(game.ReplicatedStorage.AirState)
    s.character=workspace.Character
    s.j=s.character.Humanoid.Jumping:Connect(function(active) print("OWNER_JUMP",active) end)
    s.f=s.character.Humanoid.FreeFalling:Connect(function(active) print("OWNER_FALL",active) end)
    """ };
lifecycleScene.Scripts.Add(observer);
var lifecycleLogs=new List<string>();
var lifecycleRuntime=new LuaXRuntime(lifecycleScene,output:lifecycleLogs.Add);
lifecycleRuntime.Run(observer.Id);
void Run(string source)
{
    var step=new GameScript { Source=source };
    lifecycleScene.Scripts.Add(step);
    lifecycleRuntime.Run(step.Id);
}
void LifeStep(float y,float vy)
{
    lifecycleRoot.Position=[0,y,0];
    lifecycleRoot.Velocity=[0,vy,0];
    lifecycleRuntime.SynchronizeExternalProperty(lifecycleRoot,"Position");
    lifecycleRuntime.SynchronizeExternalProperty(lifecycleRoot,"Velocity");
    lifecycleRuntime.UpdateAfterPhysicsWithContacts(.02f);
}
LifeStep(5,3);
Run("local s=require(game.ReplicatedStorage.AirState);s.character.Parent=nil");
LifeStep(5,-3);
Run("local s=require(game.ReplicatedStorage.AirState);s.character.Parent=workspace");
LifeStep(5,-3);
LifeStep(1.01f,0);
LifeStep(1.01f,0);
LifeStep(5,3);
Run("local s=require(game.ReplicatedStorage.AirState);game.ServerScriptService.AirObserver:SetProperty('Enabled',false);assert(not s.j.Connected and not s.f.Connected);print('AIR_OWNER_CLEANUP_OK')");
LifeStep(5,-3);
LifeStep(1.01f,0);
var lifecycleExpected=new[]{"OWNER_JUMP\ttrue","OWNER_FALL\tfalse","OWNER_JUMP\ttrue"};
if(!lifecycleLogs.Where(x=>x.StartsWith("OWNER_",StringComparison.Ordinal)).SequenceEqual(lifecycleExpected)
    || !lifecycleLogs.Contains("AIR_OWNER_CLEANUP_OK") || lifecycleLogs.Any(x=>x.Contains("assertion failed",StringComparison.Ordinal)))
    throw new Exception(string.Join(" | ",lifecycleLogs));
Console.WriteLine("LOCAL_HUMANOID_AIR_STATE_SIGNALS_OK");

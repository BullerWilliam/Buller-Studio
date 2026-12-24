using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
scene.Workspace.Gravity = 0;
var floor = new SceneNode { Type = "Part", Name = "Floor", Position = [0,-.5f,0], Size = [100,1,100], Anchored = true };
var model = new SceneNode { Type = "Model", Name = "Character" };
var humanoid = new SceneNode { Type = "Humanoid", Name = "Humanoid", Health = 100, MaxHealth = 100, WalkSpeed = 99 };
var root = new SceneNode { Type = "Part", Name = "HumanoidRootPart", Position = [0,1.01f,0], Size = [2,2,2], Anchored = false };
humanoid.Children.Add(new SceneNode { Type = "Folder", Name = "Running" });
model.Children.AddRange([humanoid,root]);
var seat = new SceneNode { Type = "Seat", Name = "Seat", Position = [60,0,0], Anchored = true };
scene.Workspace.Children.AddRange([floor,model,seat]);
var script = new GameScript { Source = """
    local h=workspace.Character.Humanoid
    local root=workspace.Character.HumanoidRootPart
    local signal=h.Running
    assert(typeof(signal)=="RBXScriptSignal","Running missing")
    assert(h:FindFirstChild("Running").ClassName=="Folder")
    local hits=0
    local second
    local connection=signal:Connect(function(...)
        assert(select("#",...)==1 and type(...)=="number")
        local speed=...
        assert(speed>=0)
        if speed>0 then
            local v=root.Velocity
            assert(math.abs(speed-math.sqrt(v.X*v.X+v.Z*v.Z))<.001,"actual horizontal velocity")
            assert(speed~=h.WalkSpeed,"not intended speed")
        end
        hits=hits+1
        if hits==1 then second:Disconnect() end
        print("RUN",speed)
    end)
    second=signal:Connect(function() error("stale second callback") end)
    assert(connection.Connected and typeof(connection)=="RBXScriptConnection")
    local detached=Instance.new("Humanoid")
    detached.Running:Connect(function() error("detached Running") end)
    print("READY")
    task.wait(3)
    assert(hits==9,"wrong event count "..hits)
    h:Destroy()
    assert(not connection.Connected and not second.Connected and signal:Connect(function() error("stale destroyed") end)==nil)
    detached:Destroy()
    print("RUNNING_CLEANUP")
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
void SetVelocity(float x,float y,float z)
{
    root.Velocity=[x,y,z];
    runtime.SynchronizeExternalProperty(root,"Velocity");
}
void PlaceOnFloor()
{
    root.Position=[0,1.01f,0];
    runtime.SynchronizeExternalProperty(root,"Position");
}
void Finish() => runtime.UpdateAfterPhysicsWithContacts(.02f);
void Frame()
{
    runtime.UpdateBeforePhysics(.02f);
    physics.Step(.02f);
    Finish();
}
int Count() => logs.Count(x=>x.StartsWith("RUN\t",StringComparison.Ordinal));
void ExpectCount(int count)
{
    if (Count()!=count) throw new Exception($"Expected {count}, got {Count()}: "+string.Join(" | ",logs));
}
Finish(); ExpectCount(0);
SetVelocity(3,0,4); Frame(); ExpectCount(1);
Finish(); ExpectCount(1);
SetVelocity(root.Velocity[2],0,root.Velocity[0]); Finish(); ExpectCount(1);
SetVelocity(6,0,8); Frame(); ExpectCount(2);
SetVelocity(0,0,0); Frame(); ExpectCount(3);
Finish(); ExpectCount(3);
SetVelocity(6,0,8); runtime.SetSimulationPaused(true); Finish(); ExpectCount(3);
runtime.SetSimulationPaused(false); Frame(); ExpectCount(4);
SetVelocity(6,3,8); Frame(); ExpectCount(5);
SetVelocity(20,3,0); Frame(); ExpectCount(5);
PlaceOnFloor(); SetVelocity(6,0,8); Finish(); ExpectCount(5);
Finish(); ExpectCount(6);
seat.Occupant=humanoid.Id;
runtime.SynchronizeExternalProperty(seat,"Occupant"); Finish(); ExpectCount(7);
Finish(); ExpectCount(7);
seat.Occupant=string.Empty;
runtime.SynchronizeExternalProperty(seat,"Occupant");
SetVelocity(0,0,0); Finish(); ExpectCount(7);
root.Anchored=true;
runtime.SynchronizeExternalProperty(root,"Anchored");
SetVelocity(90,0,0); Finish(); ExpectCount(7);
root.Anchored=false;
runtime.SynchronizeExternalProperty(root,"Anchored");
SetVelocity(6,0,8); Frame(); ExpectCount(8);
humanoid.Health=0;
runtime.SynchronizeExternalProperty(humanoid,"Health");
runtime.UpdateHumanoidDeaths(); Finish(); ExpectCount(9);
Finish(); ExpectCount(9);
for (var i=0;i<15;i++) runtime.Update(.25f);
if (!logs.Contains("RUNNING_CLEANUP") || logs.Any(x=>x.Contains("callback:",StringComparison.Ordinal)||x.Contains("STALE",StringComparison.Ordinal)||x.Contains("wrong event count",StringComparison.Ordinal)))
    throw new Exception(string.Join(" | ",logs));
var speeds=logs.Where(x=>x.StartsWith("RUN\t",StringComparison.Ordinal)).Select(x=>double.Parse(x[4..],System.Globalization.CultureInfo.InvariantCulture)).ToArray();
if (speeds.Length!=9 || speeds[0]<=0 || speeds[1]<=speeds[0] || speeds[2]!=0 || speeds[3]<=0 || speeds[4]!=0 || speeds[5]<=0 || speeds[6]!=0 || speeds[7]<=0 || speeds[8]!=0)
    throw new Exception(string.Join(" | ",logs));

var lifecycleScene = new GameProject();
lifecycleScene.Workspace.Gravity=0;
var lifecycleFloor = new SceneNode { Type="Part", Name="Floor", Position=[0,-.5f,0], Size=[100,1,100], Anchored=true };
var lifecycleModel = new SceneNode { Type="Model", Name="Character" };
var lifecycleHumanoid = new SceneNode { Type="Humanoid", Name="Humanoid" };
var lifecycleRoot = new SceneNode { Type="Part", Name="HumanoidRootPart", Position=[0,1.01f,0], Size=[2,2,2], Anchored=false };
lifecycleModel.Children.AddRange([lifecycleHumanoid,lifecycleRoot]);
lifecycleScene.Workspace.Children.AddRange([lifecycleFloor,lifecycleModel]);
var stateNode = new SceneNode { Type="ModuleScript", Name="RunningState" };
lifecycleScene.ReplicatedStorage.Children.Add(stateNode);
lifecycleScene.Scripts.Add(new GameScript { Id=stateNode.Id, Name=stateNode.Name, Source="return {}" });
var observerNode = new SceneNode { Type="Script", Name="RunningObserver" };
lifecycleScene.ServerScriptService.Children.Add(observerNode);
var observer = new GameScript { Id=observerNode.Id, Name=observerNode.Name, Source="""
    local state=require(game.ReplicatedStorage.RunningState)
    state.character=workspace.Character
    state.count=0
    state.connection=state.character.Humanoid.Running:Connect(function(speed)
        assert(speed>0)
        state.count=state.count+1
        print("OWNER_RUN")
        print("OWNER_SPEED",speed)
    end)
    """ };
lifecycleScene.Scripts.Add(observer);
var lifecycleLogs=new List<string>();
var lifecycleRuntime=new LuaXRuntime(lifecycleScene, output:lifecycleLogs.Add);
lifecycleRuntime.Run(observer.Id);
void Run(string source)
{
    var step=new GameScript { Source=source };
    lifecycleScene.Scripts.Add(step);
    lifecycleRuntime.Run(step.Id);
}
void LifeVelocity(float x,float z=0)
{
    lifecycleRoot.Velocity=[x,0,z];
    lifecycleRuntime.SynchronizeExternalProperty(lifecycleRoot,"Velocity");
    lifecycleRuntime.UpdateAfterPhysicsWithContacts(.02f);
}
LifeVelocity(3);
LifeVelocity(3);
LifeVelocity(0,3);
Run("local s=require(game.ReplicatedStorage.RunningState);assert(s.count==1,'unchanged speed must deduplicate');s.character.Parent=nil");
LifeVelocity(4);
Run("local s=require(game.ReplicatedStorage.RunningState);assert(s.count==1);s.character.Parent=workspace");
LifeVelocity(3);
LifeVelocity(3);
LifeVelocity(0,3);
Run("local s=require(game.ReplicatedStorage.RunningState);assert(s.count==2,'same-speed reattach did not deliver a fresh observation');game.ServerScriptService.RunningObserver:SetProperty('Enabled',false);assert(not s.connection.Connected);print('RUNNING_OWNER_DISABLED')");
LifeVelocity(7);
Run("local s=require(game.ReplicatedStorage.RunningState);assert(s.count==2);print('RUNNING_OWNER_CLEANUP_OK')");
var lifecycleSpeeds=lifecycleLogs.Where(x=>x.StartsWith("OWNER_SPEED",StringComparison.Ordinal)).ToArray();
if (!lifecycleSpeeds.SequenceEqual(["OWNER_SPEED\t3","OWNER_SPEED\t3"])
    || lifecycleLogs.Count(x=>x=="OWNER_RUN")!=2 || !lifecycleLogs.Contains("RUNNING_OWNER_DISABLED")
    || !lifecycleLogs.Contains("RUNNING_OWNER_CLEANUP_OK")
    || lifecycleLogs.Any(x=>x.Contains("assertion failed",StringComparison.Ordinal) || x.StartsWith("Script:",StringComparison.Ordinal)))
    throw new Exception("Same-speed reattach or cleanup regression: " + string.Join(" | ",lifecycleLogs));
Console.WriteLine("HUMANOID_RUNNING_SIGNAL_OK");

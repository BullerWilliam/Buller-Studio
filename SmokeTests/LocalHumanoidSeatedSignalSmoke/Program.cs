using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
scene.Workspace.Gravity=0;
var model=new SceneNode { Type="Model", Name="Character" };
var h=new SceneNode { Type="Humanoid", Name="Humanoid", Health=100, MaxHealth=100 };
var root=new SceneNode { Type="Part", Name="HumanoidRootPart", Position=[0,3,0], Size=[2,2,2], Anchored=false };
h.Children.Add(new SceneNode { Type="Folder", Name="Seated" });
model.Children.AddRange([h,root]);
var chair=new SceneNode { Type="Seat", Name="Chair", Position=[0,0,0], Size=[4,1,4], Anchored=true };
var vehicle=new SceneNode { Type="VehicleSeat", Name="Vehicle", Position=[10,0,0], Size=[4,1,4], Anchored=true };
var initialModel=new SceneNode { Type="Model", Name="AlreadySeated" };
var initialH=new SceneNode { Type="Humanoid", Name="Humanoid", Health=100 };
var initialRoot=new SceneNode { Type="Part", Name="HumanoidRootPart", Position=[30,3,0], Anchored=true };
initialModel.Children.AddRange([initialH,initialRoot]);
var initialSeat=new SceneNode { Type="Seat", Name="InitialSeat", Position=[30,0,0], Anchored=true, Occupant=initialH.Id };
scene.Workspace.Children.AddRange([model,chair,vehicle,initialModel,initialSeat]);
var script=new GameScript { Source="""
    local h=workspace.Character.Humanoid
    local signal=h.Seated
    assert(typeof(signal)=="RBXScriptSignal","Seated missing")
    assert(h:FindFirstChild("Seated").ClassName=="Folder")
    local chair=workspace.Chair
    local vehicle=workspace.Vehicle
    local stale
    local conn=signal:Connect(function(...)
        assert(select("#",...)==2,"exact two arguments")
        local active,seat=...
        assert(type(active)=="boolean")
        if stale then stale:Disconnect() end
        if active then
            assert(seat==chair or seat==vehicle,"actual Seat identity")
            assert(seat.Occupant==h and h.SeatPart==seat and h.Sit,"committed seat state")
            print("SEATED",seat.Name)
        else
            assert(seat==nil,"exit uses nil seat")
            print("UNSEATED")
        end
    end)
    stale=signal:Connect(function() error("stale seat callback") end)
    assert(conn.Connected and typeof(conn)=="RBXScriptConnection")
    workspace.AlreadySeated.Humanoid.Seated:Connect(function() error("synthetic initial seat") end)
    local detached=Instance.new("Humanoid")
    detached.Seated:Connect(function() error("detached humanoid seat") end)
    print("READY")
    task.wait(2)
    h:Destroy()
    assert(not conn.Connected and not stale.Connected and signal:Connect(function() error("stale destroyed") end)==nil)
    detached:Destroy()
    print("SEATED_CLEANUP")
    """ };
scene.Scripts.Add(script);
var logs=new List<string>();
var runtime=new LuaXRuntime(scene, output: logs.Add);
runtime.Run(script.Id);
if (!logs.SequenceEqual(["READY"])) throw new Exception(string.Join(" | ",logs));
var interaction=new SeatInteractionService(scene,h,root);
void Sync(IEnumerable<SceneNode> changed)
{
    foreach (var node in changed)
    {
        if(node.Type is "Seat" or "VehicleSeat") runtime.SynchronizeExternalProperty(node,"Occupant");
        else
        {
            runtime.SynchronizeExternalProperty(node,"Position");
            runtime.SynchronizeExternalProperty(node,"Rotation");
            runtime.SynchronizeExternalProperty(node,"Velocity");
            runtime.SynchronizeExternalProperty(node,"Anchored");
        }
    }
}
void Finish() => runtime.UpdateAfterPhysicsWithContacts(.02f);
void Sit(SceneNode seat)
{
    Sync(interaction.Sit(seat,h));
    if(seat.Occupant!=h.Id || !interaction.IsSeated) throw new Exception("Host seating failed");
    Finish();
}
Finish();
Sit(chair);
Finish();
Sit(chair);
vehicle.VehicleSeatDisabled=true;
runtime.SynchronizeExternalProperty(vehicle,"Disabled");
if(interaction.Sit(vehicle,h).Count!=0) throw new Exception("Disabled seat accepted");
Finish();
vehicle.VehicleSeatDisabled=false;
runtime.SynchronizeExternalProperty(vehicle,"Disabled");
Sit(vehicle);
Finish();
Sync(interaction.BeforePhysics(true)); Finish(); Finish();
Sit(chair);
runtime.RemoveExternalSubtree(chair);
Sync(interaction.BeforePhysics(false)); Finish(); Finish();
Sit(vehicle);
vehicle.VehicleSeatDisabled=true;
runtime.SynchronizeExternalProperty(vehicle,"Disabled");
Sync(interaction.BeforePhysics(false)); Finish(); Finish();
for(var i=0;i<10;i++) runtime.Update(.25f);
var expected=new[]{"READY","SEATED\tChair","UNSEATED","SEATED\tVehicle","UNSEATED",
    "SEATED\tChair","UNSEATED","SEATED\tVehicle","UNSEATED","SEATED_CLEANUP",$"{script.Name} finished."};
if(!logs.SequenceEqual(expected)) throw new Exception(string.Join(" | ",logs));
var lifecycleScene=new GameProject();
var lifecycleModel=new SceneNode { Type="Model", Name="Character" };
var lifecycleH=new SceneNode { Type="Humanoid", Name="Humanoid", Health=100 };
var lifecycleRoot=new SceneNode { Type="Part", Name="HumanoidRootPart", Position=[0,3,0], Anchored=false };
lifecycleModel.Children.AddRange([lifecycleH,lifecycleRoot]);
var lifecycleSeat=new SceneNode { Type="Seat", Name="ActualSeat", Position=[0,0,0], Anchored=true };
var staleSeat=new SceneNode { Type="Seat", Name="OffWorldSeat", Occupant=lifecycleH.Id };
lifecycleScene.ReplicatedStorage.Children.Add(staleSeat);
lifecycleScene.Workspace.Children.AddRange([lifecycleModel,lifecycleSeat]);
var stateNode=new SceneNode { Type="ModuleScript", Name="SeatState" };
lifecycleScene.ReplicatedStorage.Children.Add(stateNode);
lifecycleScene.Scripts.Add(new GameScript { Id=stateNode.Id, Name=stateNode.Name, Source="return {}" });
var observerNode=new SceneNode { Type="Script", Name="SeatObserver" };
lifecycleScene.ServerScriptService.Children.Add(observerNode);
var observer=new GameScript { Id=observerNode.Id, Name=observerNode.Name, Source="""
    local s=require(game.ReplicatedStorage.SeatState)
    s.character=workspace.Character
    s.conn=s.character.Humanoid.Seated:Connect(function(active,seat)
        assert(active and seat==workspace.ActualSeat,"not off-world or detached")
        print("OWNER_SEATED")
    end)
    """ };
lifecycleScene.Scripts.Add(observer);
var lifecycleLogs=new List<string>();
var lifecycleRuntime=new LuaXRuntime(lifecycleScene,output:lifecycleLogs.Add);
lifecycleRuntime.Run(observer.Id);
var lifecycleInteraction=new SeatInteractionService(lifecycleScene,lifecycleH,lifecycleRoot);
void Run(string source)
{
    var step=new GameScript { Source=source };
    lifecycleScene.Scripts.Add(step);
    lifecycleRuntime.Run(step.Id);
}
void LifeSync(IEnumerable<SceneNode> changed)
{
    foreach(var node in changed)
    {
        if(node.Type is "Seat" or "VehicleSeat") lifecycleRuntime.SynchronizeExternalProperty(node,"Occupant");
        else
        {
            lifecycleRuntime.SynchronizeExternalProperty(node,"Position");
            lifecycleRuntime.SynchronizeExternalProperty(node,"Rotation");
            lifecycleRuntime.SynchronizeExternalProperty(node,"Velocity");
            lifecycleRuntime.SynchronizeExternalProperty(node,"Anchored");
        }
    }
    lifecycleRuntime.UpdateAfterPhysicsWithContacts(.02f);
}
LifeSync([]);
LifeSync(lifecycleInteraction.Sit(lifecycleSeat,lifecycleH));
Run("local s=require(game.ReplicatedStorage.SeatState);s.character.Parent=nil");
LifeSync(lifecycleInteraction.BeforePhysics(false));
Run("local s=require(game.ReplicatedStorage.SeatState);s.character.Parent=workspace");
LifeSync([]);
LifeSync(lifecycleInteraction.Sit(lifecycleSeat,lifecycleH));
Run("local s=require(game.ReplicatedStorage.SeatState);game.ServerScriptService.SeatObserver:SetProperty('Enabled',false);assert(not s.conn.Connected);print('SEATED_OWNER_CLEANUP_OK')");
LifeSync(lifecycleInteraction.BeforePhysics(true));
LifeSync(lifecycleInteraction.Sit(lifecycleSeat,lifecycleH));
if(lifecycleLogs.Count(x=>x=="OWNER_SEATED")!=2 || !lifecycleLogs.Contains("SEATED_OWNER_CLEANUP_OK")
    || lifecycleLogs.Any(x=>x.Contains("not off-world or detached",StringComparison.Ordinal)||x.Contains("assertion failed",StringComparison.Ordinal)))
    throw new Exception(string.Join(" | ",lifecycleLogs));
Console.WriteLine("LOCAL_HUMANOID_SEATED_SIGNAL_OK");

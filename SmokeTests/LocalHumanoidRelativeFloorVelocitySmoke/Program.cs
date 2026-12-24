using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
scene.Workspace.Gravity=0;
var floor=new SceneNode { Type="Part", Name="MovingFloor", Position=[0,-.5f,0], Size=[20,1,20], Anchored=false, Velocity=[2,0,1], Material="Wood" };
var secondFloor=new SceneNode { Type="Part", Name="SecondFloor", Position=[40,-.5f,0], Size=[20,1,20], Anchored=false, Velocity=[-2,0,3], Material="Metal" };
var staticFloor=new SceneNode { Type="Part", Name="StaticFloor", Position=[80,-.5f,0], Size=[20,1,20], Anchored=true, Velocity=[20,0,20], Material="Concrete" };
var model=new SceneNode { Type="Model", Name="Character" };
var humanoid=new SceneNode { Type="Humanoid", Name="Humanoid", Health=100, WalkSpeed=99 };
var root=new SceneNode { Type="Part", Name="HumanoidRootPart", Position=[0,1.01f,0], Size=[2,2,2], Anchored=false, Velocity=[8,0,4] };
humanoid.Children.Add(new SceneNode { Type="Folder", Name="GetRelativeVelocityAtFloor" });
model.Children.AddRange([humanoid,root]);
var airborne=new SceneNode { Type="Model", Name="Airborne" };
airborne.Children.AddRange([new SceneNode { Type="Humanoid", Name="Humanoid" }, new SceneNode { Type="Part", Name="HumanoidRootPart", Position=[-40,20,0], Anchored=false, Velocity=[1,2,3] }]);
var noRoot=new SceneNode { Type="Model", Name="NoRoot" };
noRoot.Children.Add(new SceneNode { Type="Humanoid", Name="Humanoid" });
var module=new SceneNode { Type="ModuleScript", Name="FloorState" };
scene.ReplicatedStorage.Children.Add(module);
scene.Scripts.Add(new GameScript { Id=module.Id, Name=module.Name, Source="return {}" });
scene.Workspace.Children.AddRange([floor,secondFloor,staticFloor,model,airborne,noRoot]);
var logs=new List<string>();
var runtime=new LuaXRuntime(scene, output: logs.Add);
void Run(string source,string expected)
{
    var script=new GameScript { Source=source };
    scene.Scripts.Add(script);
    var prior=logs.Count;
    runtime.Run(script.Id);
    var actual=logs.Skip(prior).ToArray();
    if(!actual.SequenceEqual([expected,$"{script.Name} finished."])) throw new Exception(string.Join(" | ",actual));
}
Run("""
    local h=workspace.Character.Humanoid
    assert(type(h.GetRelativeVelocityAtFloor)=="function","GetRelativeVelocityAtFloor missing")
    local collision=h:FindFirstChild("GetRelativeVelocityAtFloor")
    assert(collision.ClassName=="Folder")
    collision:Destroy()
    assert(type(h.GetRelativeVelocityAtFloor)=="function")
    local v=h:GetRelativeVelocityAtFloor()
    assert(typeof(v)=="Vector3" and v==Vector3.new(6,0,3))
    assert(h.GetRelativeVelocityAtFloor()==v and h.WalkSpeed==99)
    assert(workspace.Airborne.Humanoid:GetRelativeVelocityAtFloor()==Vector3.new(1,2,3))
    assert(workspace.NoRoot.Humanoid:GetRelativeVelocityAtFloor()==Vector3.zero)
    local detached=Instance.new("Humanoid")
    assert(detached:GetRelativeVelocityAtFloor()==Vector3.zero)
    detached:Destroy()
    assert(not pcall(function() detached:GetRelativeVelocityAtFloor() end))
    assert(not pcall(function() h:GetRelativeVelocityAtFloor(1) end))
    local state=require(game.ReplicatedStorage.FloorState)
    state.character=workspace.Character
    state.h=h
    state.saved=v
    print("FLOOR_INITIAL_OK")
    ""","FLOOR_INITIAL_OK");
void Sync(SceneNode node)
{
    runtime.SynchronizeExternalProperty(node,"Position");
    runtime.SynchronizeExternalProperty(node,"Velocity");
}
void Finish() => runtime.UpdateAfterPhysicsWithContacts(.02f);
void Place(float x,float y,float z,float vx,float vy,float vz)
{
    root.Position=[x,y,z]; root.Velocity=[vx,vy,vz]; Sync(root);
}
var physics=new PhysicsSimulationService(scene,Sync);
runtime.UpdateBeforePhysics(.02f);
physics.Step(.02f);
Finish();
Run("""
    local h=workspace.Character.Humanoid
    local expected=workspace.Character.HumanoidRootPart.Velocity-workspace.MovingFloor.Velocity
    assert((h:GetRelativeVelocityAtFloor()-expected).Magnitude<.001)
    assert(h.FloorMaterial=="Wood")
    print("FLOOR_PHYSICAL_OK")
    ""","FLOOR_PHYSICAL_OK");
floor.Position=[0,-.5f,0]; floor.Velocity=[4,0,-1]; Sync(floor);
Place(0,1.01f,0,8,0,4);
Finish();
Place(0,1.01f,0,10,4,-2);
floor.Velocity=[99,0,99]; Sync(floor);
Finish();
Run("""
    local h=workspace.Character.Humanoid
    assert(h:GetState()=="Jumping")
    assert(h:GetRelativeVelocityAtFloor()==Vector3.new(6,4,-1),"upward airborne sample must not recache nearby floor")
    print("FLOOR_NEAR_AIR_CACHE_OK")
    ""","FLOOR_NEAR_AIR_CACHE_OK");
Place(0,8,0,10,4,-2);
Finish();
Run("""
    local h=workspace.Character.Humanoid
    local state=require(game.ReplicatedStorage.FloorState)
    assert(h:GetRelativeVelocityAtFloor()==Vector3.new(6,4,-1),"last actually observed grounded floor")
    assert(state.saved==Vector3.new(6,0,3) and h.FloorMaterial=="Air")
    print("FLOOR_AIR_CACHE_OK")
    ""","FLOOR_AIR_CACHE_OK");
Place(40,1.01f,0,5,0,8);
Finish();
Run("""
    local h=workspace.Character.Humanoid
    assert(h:GetRelativeVelocityAtFloor()==Vector3.new(7,0,5) and h.FloorMaterial=="Metal")
    print("FLOOR_SWITCH_OK")
    ""","FLOOR_SWITCH_OK");
Place(80,1.01f,0,3,0,4);
Finish();
Run("""
    local h=workspace.Character.Humanoid
    assert(h:GetRelativeVelocityAtFloor()==Vector3.new(3,0,4) and h.FloorMaterial=="Concrete")
    print("FLOOR_STATIC_OK")
    ""","FLOOR_STATIC_OK");
Place(40,1.01f,0,5,0,8);
Finish();
if(!GameProjectStore.CanParentNode(scene,model,scene.Workspace)) throw new Exception("Test model has an invalid Workspace subtree.");
Run("local s=require(game.ReplicatedStorage.FloorState); s.character.Parent=nil; print('FLOOR_DETACH_OK')","FLOOR_DETACH_OK");
if(scene.Workspace.Children.Contains(model)) throw new Exception("Actual model did not detach.");
Place(40,8,0,3,4,5); Finish();
Run("local s=require(game.ReplicatedStorage.FloorState);s.character:SetProperty('Parent',workspace);assert(s.character.Parent==workspace);print('FLOOR_REATTACH_OK')","FLOOR_REATTACH_OK");
Finish();
if(!scene.Workspace.Children.Contains(model)) throw new Exception("Actual model did not reattach.");
Run("""
    local h=require(game.ReplicatedStorage.FloorState).h
    assert(h:GetRelativeVelocityAtFloor()==Vector3.new(3,4,5),"no stale cache after detached character")
    print("FLOOR_REATTACH_RESET_OK")
    ""","FLOOR_REATTACH_RESET_OK");
Place(40,1.01f,0,5,0,8);
Finish();
runtime.RemoveExternalSubtree(root);
var replacement=new SceneNode { Type="Part", Name="HumanoidRootPart", Position=[40,8,0], Size=[2,2,2], Anchored=false, Velocity=[2,3,4] };
model.Children.Add(replacement);
runtime.RegisterExternalSubtree(replacement);
Run("""
    local h=require(game.ReplicatedStorage.FloorState).h
    assert(h:GetRelativeVelocityAtFloor()==Vector3.new(2,3,4),"replacement root cannot inherit stale floor")
    print("FLOOR_ROOT_RESET_OK")
    ""","FLOOR_ROOT_RESET_OK");
runtime.RemoveExternalSubtree(replacement);
Run("""
    local h=require(game.ReplicatedStorage.FloorState).h
    assert(h:GetRelativeVelocityAtFloor()==Vector3.zero)
    print("FLOOR_NO_ROOT_OK")
    ""","FLOOR_NO_ROOT_OK");
Console.WriteLine("LOCAL_HUMANOID_RELATIVE_FLOOR_VELOCITY_OK");

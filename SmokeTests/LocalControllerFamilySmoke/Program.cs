using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
Run(scene, """
    local rig=Instance.new("Model",workspace); rig.Name="Rig"
    local part=Instance.new("Part",rig); part.Name="Root"; part.Anchored=true
    local floorSensor=Instance.new("ControllerPartSensor",part); floorSensor.Name="GroundSensor"; floorSensor.UpdateType=Enum.SensorUpdateType.Manual
    local climbSensor=Instance.new("ControllerPartSensor",part); climbSensor.Name="ClimbSensor"; climbSensor.SensorMode=Enum.SensorMode.Ladder; climbSensor.UpdateType=Enum.SensorUpdateType.Manual
    local m=Instance.new("ControllerManager",rig); assert(m,"create ControllerManager")
    local g=Instance.new("GroundController",m); g.Name="Ground"
    local a=Instance.new("AirController",m); a.Name="Air"
    local c=Instance.new("ClimbController",m); c.Name="Climb"
    local s=Instance.new("SwimController",m); s.Name="Swim"
    assert(g:IsA("ControllerBase") and a:IsA("ControllerBase") and c:IsA("ControllerBase") and s:IsA("ControllerBase") and not Instance.new("ControllerBase"),"controller inheritance")
    assert(m.Parent==rig and #m:GetChildren()==4 and m.UpDirection==Vector3.new(0,1,0),"manager hierarchy")
    m.RootPart=part; m.GroundSensor=floorSensor; m.ClimbSensor=climbSensor
    local selectionChanges=0
    m:GetPropertyChangedSignal("ActiveController"):Connect(function() selectionChanges=selectionChanges+1 end)
    m.ActiveController=g; m.ActiveController=g; m.ActiveController=a; m.ActiveController=nil; m.ActiveController=c
    assert(m.ActiveController==c and selectionChanges==4 and m.RootPart==part and m.GroundSensor==floorSensor and m.ClimbSensor==climbSensor,"typed references and selection")
    assert(not c.Active and not pcall(function() c.Active=true end),"unimplemented physical activation is not falsely marked active")
    assert(not pcall(function() m.ActiveController=part end) and not pcall(function() m.RootPart=g end) and not pcall(function() m.GroundSensor=part end),"invalid ref rejection")
    m.BaseMoveSpeed=18.5; m.BaseTurnSpeed=7.25
    local changes=0
    m:GetPropertyChangedSignal("UpDirection"):Connect(function() changes=changes+1 end)
    m.UpDirection=Vector3.new(0,0,9); m.UpDirection=Vector3.new(0,0,3); m.UpDirection=Vector3.zero
    m.FacingDirection=Vector3.new(3,0,0)
    m.MovingDirection=Vector3.new(3,4,0)
    assert(m.UpDirection==Vector3.new(0,0,1) and changes==1 and m.FacingDirection==Vector3.new(1,0,0) and math.abs(m.MovingDirection.Magnitude-1)<.00001,"normalized vectors")
    m.MovingDirection=Vector3.new(.25,.5,0)
    assert(m.MovingDirection==Vector3.new(.25,.5,0) and m.BaseMoveSpeed==18.5 and m.BaseTurnSpeed==7.25,"partial direction magnitude")
    g.MoveSpeedFactor=2; g.BalanceRigidityEnabled=true
    g.AccelerationTime=.25; g.DecelerationTime=.5; g.Friction=.75; g.FrictionWeight=3; g.GroundOffset=2.5; g.TurnSpeedFactor=1.5; g.BalanceMaxTorque=500; g.BalanceSpeed=8
    g.AccelerationLean=.125; g.StandForce=750; g.StandSpeed=12
    a.MaintainAngularMomentum=true; a.MaintainLinearMomentum=false; a.MoveMaxForce=320; a.TurnMaxTorque=650; a.BalanceMaxTorque=700; a.BalanceSpeed=10; a.TurnSpeedFactor=2
    c.AccelerationTime=.75; c.BalanceMaxTorque=800; c.BalanceSpeed=5; c.MoveMaxForce=850
    s.AccelerationTime=.5; s.PitchMaxTorque=100; s.PitchSpeedFactor=2; s.RollMaxTorque=150; s.RollSpeedFactor=3
    assert(g.MoveSpeedFactor==2 and g.BalanceRigidityEnabled and g.AccelerationTime==.25 and g.DecelerationTime==.5 and g.Friction==.75 and g.FrictionWeight==3 and g.GroundOffset==2.5 and g.TurnSpeedFactor==1.5 and g.BalanceMaxTorque==500 and g.BalanceSpeed==8 and g.AccelerationLean==.125 and g.StandForce==750 and g.StandSpeed==12,"ground properties")
    assert(a.MaintainAngularMomentum and not a.MaintainLinearMomentum and a.MoveMaxForce==320 and a.TurnMaxTorque==650 and a.BalanceMaxTorque==700 and a.BalanceSpeed==10 and a.TurnSpeedFactor==2,"air properties")
    assert(c.AccelerationTime==.75 and c.BalanceMaxTorque==800 and c.BalanceSpeed==5 and c.MoveMaxForce==850,"climb properties")
    assert(s.AccelerationTime==.5 and s.PitchMaxTorque==100 and s.PitchSpeedFactor==2 and s.RollMaxTorque==150 and s.RollSpeedFactor==3,"swim properties")
    assert(not pcall(function() g.MoveSpeedFactor=-1 end) and not pcall(function() a.MaintainAngularMomentum=5 end),"typed property rejection")
    local clone=rig:Clone(); clone.Name="RigCopy"; clone:SetProperty("Parent",workspace)
    assert(clone.ControllerManager.ActiveController==clone.ControllerManager.Climb and clone.ControllerManager.RootPart==clone.Root and clone.ControllerManager.GroundSensor==clone.Root.GroundSensor,"clone remap")
    clone.ControllerManager.Ground.MoveSpeedFactor=4
    assert(g.MoveSpeedFactor==2,"clone independence")
    local removed=0
    clone.ControllerManager:GetPropertyChangedSignal("ActiveController"):Connect(function() removed=removed+1 end)
    clone.ControllerManager.Climb:Destroy()
    assert(clone.ControllerManager.ActiveController==nil and m.ActiveController==c and removed==1,"destroy selected controller")
    clone.Root:Destroy()
    assert(clone.ControllerManager.RootPart==nil and clone.ControllerManager.GroundSensor==nil and clone.ControllerManager.ClimbSensor==nil,"destroy referenced sensors/root")
    print("LOCAL_CONTROLLER_FAMILY_OK")
    ""","LOCAL_CONTROLLER_FAMILY_OK");
var restored=JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(scene,GameProjectStore.JsonOptions),GameProjectStore.JsonOptions)!;
GameProjectStore.EnsureProject(restored);
Run(restored,"""
    local r=workspace.Rig
    local m=r.ControllerManager
    assert(m.RootPart==r.Root and m.GroundSensor==r.Root.GroundSensor and m.ClimbSensor==r.Root.ClimbSensor and m.ActiveController==m.Climb,"restored references")
    assert(m.BaseMoveSpeed==18.5 and m.UpDirection==Vector3.new(0,0,1) and m.MovingDirection==Vector3.new(.25,.5,0),"restored manager settings")
    assert(m.Ground.MoveSpeedFactor==2 and m.Ground.StandForce==750 and m.Air.TurnMaxTorque==650 and m.Climb.MoveMaxForce==850 and m.Swim.RollSpeedFactor==3,"restored controller fields")
    assert(workspace.RigCopy.ControllerManager.RootPart==nil and workspace.RigCopy.ControllerManager.ActiveController==nil and workspace.RigCopy.ControllerManager.Ground.MoveSpeedFactor==4,"restored clone")
    print("LOCAL_CONTROLLER_FAMILY_RELOAD_OK")
    ""","LOCAL_CONTROLLER_FAMILY_RELOAD_OK");

static void Run(GameProject scene,string source,string sentinel)
{
    scene.Scripts.Clear();
    var script=new GameScript { Source=source };
    scene.Scripts.Add(script);
    var logs=new List<string>();
    new LuaXRuntime(scene, output: logs.Add).Run(script.Id);
    if (!logs.SequenceEqual([sentinel,$"{script.Name} finished."])) throw new Exception(string.Join(Environment.NewLine,logs));
    Console.WriteLine(sentinel);
}

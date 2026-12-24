using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
Run(scene, """
    local holder=Instance.new("Model",workspace); holder.Name="SensorRig"
    local root=Instance.new("Part",holder); root.Name="Root"; root.Anchored=true; root.Position=Vector3.new(100,10,0); root.Size=Vector3.new(2,2,2)
    local sensor=Instance.new("ControllerPartSensor",root)
    assert(sensor,"create ControllerPartSensor")
    assert(sensor.Parent==root and sensor:IsA("SensorBase") and sensor:IsA("ControllerSensor"),"sensor inheritance")
    assert(sensor.UpdateType==Enum.SensorUpdateType.OnRead and sensor.SensorMode==Enum.SensorMode.Floor and sensor.LadderSearchHeight==6 and sensor.LadderSearchOffset==5,"sensor defaults")
    sensor.SearchDistance=10
    local floor=Instance.new("Part",holder); floor.Name="Floor"; floor.Anchored=true; floor.Position=Vector3.new(100,4,0); floor.Size=Vector3.new(10,2,10); floor.Material=Enum.Material.Brick
    local near=Instance.new("Part",holder); near.Name="Near"; near.Anchored=true; near.Position=Vector3.new(100,7,0); near.Size=Vector3.new(4,2,4); near.Material=Enum.Material.Grass
    local outputs=0
    sensor.OnSensorOutputChanged:Connect(function() outputs=outputs+1 end)
    assert(sensor.SensedPart==near and sensor.SensedMaterial==Enum.Material.Grass,"nearest local floor")
    assert(sensor.HitFrame.Position==Vector3.new(100,8,0) and sensor.HitNormal==Vector3.new(0,1,0) and outputs==1,"hit output and event")
    sensor:Sense()
    assert(sensor.SensedPart==near and outputs==1,"unchanged outputs")
    near.CanCollide=false
    assert(sensor.SensedPart==floor and sensor.SensedMaterial==Enum.Material.Brick and sensor.HitFrame.Position.Y==5 and outputs==2,"respect collision and recompute")
    sensor.SearchDistance=2
    assert(sensor.SensedPart==nil and sensor.SensedMaterial==Enum.Material.Air and outputs==3,"out of range")
    sensor.SensorMode=Enum.SensorMode.Ladder
    assert(not pcall(function() local unsupported=sensor.SensedPart end),"automatic ladder explicit unsupported")
    sensor.UpdateType=Enum.SensorUpdateType.Manual
    sensor.SensorMode=Enum.SensorMode.Ladder
    sensor.SearchDistance=8
    sensor.LadderSearchHeight=9; sensor.LadderSearchOffset=2.5
    sensor.SensedPart=floor; sensor.SensedMaterial=Enum.Material.Brick
    sensor.HitFrame=CFrame.new(100,4,0); sensor.HitNormal=Vector3.new(0,0,1)
    assert(sensor.SensedPart==floor and sensor.HitFrame.Position.Y==4 and sensor.HitNormal.Z==1,"manual outputs")
    local count=outputs
    sensor.HitNormal=Vector3.new(0,0,1); sensor.SensedPart=floor
    assert(outputs==count,"manual dedupe")
    assert(not pcall(function() sensor.SensedPart=holder end) and not pcall(function() sensor.HitNormal={} end) and not pcall(function() sensor.SensorMode="bad" end),"invalid values")
    sensor.LadderSearchHeight=-5; assert(sensor.LadderSearchHeight==0,"ladder height clamp"); sensor.LadderSearchHeight=9
    floor.Position=Vector3.new(120,4,0)
    assert(sensor.SensedPart==floor and sensor.HitFrame.Position.X==100 and outputs==count,"manual mode stable despite part move")
    local copy=holder:Clone(); copy.Name="SensorCopy"; copy.Parent=workspace
    local cloneSensor=copy.Root.ControllerPartSensor
    assert(cloneSensor.SensedPart==copy.Floor and cloneSensor.HitNormal.Z==1 and cloneSensor.SensorMode==Enum.SensorMode.Ladder,"clone remapped")
    local cleared=0
    cloneSensor.OnSensorOutputChanged:Connect(function() cleared=cleared+1 end)
    copy.Floor:Destroy()
    assert(cloneSensor.SensedPart==nil and sensor.SensedPart==floor and cleared==1,"destroy only clears cloned target")
    print("CONTROLLER_PART_SENSOR_OK")
    ""","CONTROLLER_PART_SENSOR_OK");
var restored=JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(scene,GameProjectStore.JsonOptions),GameProjectStore.JsonOptions)!;
GameProjectStore.EnsureProject(restored);
Run(restored,"""
    local holder=workspace.SensorRig
    local sensor=holder.Root.ControllerPartSensor
    assert(sensor.SensedPart==holder.Floor and sensor.UpdateType==Enum.SensorUpdateType.Manual and sensor.SensorMode==Enum.SensorMode.Ladder and sensor.SearchDistance==8,"restored references and configuration")
    assert(sensor.HitNormal.Z==1 and sensor.HitFrame.Position.X==100 and sensor.LadderSearchHeight==9 and sensor.LadderSearchOffset==2.5,"restored manual data")
    assert(workspace.SensorCopy.Root.ControllerPartSensor.SensedPart==nil,"restored cleared ref")
    print("CONTROLLER_PART_SENSOR_RELOAD_OK")
    ""","CONTROLLER_PART_SENSOR_RELOAD_OK");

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

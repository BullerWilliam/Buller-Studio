using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
scene.Workspace.Gravity = 0;
var sensor = new SceneNode { Type = "Part", Name = "Sensor", Anchored = true, CanCollide = false, Size = [2,2,2] };
var probe = new SceneNode { Type = "Part", Name = "Probe", Anchored = false, CanCollide = false, Position = [-3,0,0], Size = [1,1,1], Velocity = [25,0,0] };
scene.Workspace.Children.AddRange([sensor,probe]);
var script = new GameScript { Source = """
    local sensor=workspace.Sensor
    local second
    local first
    first=sensor.Touched:Connect(function(hit)
        assert(hit==workspace.Probe)
        first:Disconnect()
        assert(not first.Connected)
        second:Disconnect()
        print("TOUCH_START")
    end)
    assert(typeof(first)=="RBXScriptConnection" and first.Connected)
    second=sensor.Touched:Connect(function() print("STALE_SECOND") end)
    local ended=sensor.TouchEnded:Connect(function(hit)
        assert(hit==workspace.Probe)
        print("TOUCH_END")
    end)
    assert(typeof(ended)=="RBXScriptConnection" and ended.Connected)
    local stale=sensor.Touched:Connect(function() print("STALE") end)
    stale:Disconnect()
    stale:Disconnect()
    assert(not stale.Connected)
    print("CONNECTIONS_OK")
    task.wait(.25)
    assert(not first.Connected and not second.Connected and ended.Connected)
    sensor:SetProperty("CanTouch",false)
    assert(not ended.Connected)
    assert(not pcall(function() sensor.Touched:Connect(function() end) end))
    sensor:SetProperty("CanTouch",true)
    local destroyed=sensor.Touched:Connect(function() print("STALE_DESTROYED") end)
    sensor:Destroy()
    assert(not destroyed.Connected)
    print("CLEANUP_OK")
    """ };
scene.Scripts.Add(script);
var logs=new List<string>();
var runtime=new LuaXRuntime(scene, output: logs.Add);
runtime.Run(script.Id);
if (!logs.SequenceEqual(["CONNECTIONS_OK"])) throw new Exception(string.Join(" | ",logs));
var physics=new PhysicsSimulationService(scene,node=>{
    runtime.SynchronizeExternalProperty(node,"Position");
    runtime.SynchronizeExternalProperty(node,"Velocity");
});
void Frame(){runtime.UpdateBeforePhysics(.1f);physics.Step(.1f);runtime.UpdateTouched(.1f);}
Frame();
if (!logs.SequenceEqual(["CONNECTIONS_OK","TOUCH_START"])) throw new Exception(string.Join(" | ",logs));
Frame();
if (!logs.SequenceEqual(["CONNECTIONS_OK","TOUCH_START","TOUCH_END"])) throw new Exception(string.Join(" | ",logs));
Frame();
if (!logs.SequenceEqual(["CONNECTIONS_OK","TOUCH_START","TOUCH_END","CLEANUP_OK",$"{script.Name} finished."])) throw new Exception(string.Join(" | ",logs));
Console.WriteLine("Touch connection, physical contact and cleanup passed.");

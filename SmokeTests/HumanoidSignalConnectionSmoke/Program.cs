using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
var model=new SceneNode { Type="Model", Name="Character" };
var humanoid=new SceneNode { Type="Humanoid", Name="Humanoid", Health=100, MaxHealth=100 };
var root=new SceneNode { Type="Part", Name="HumanoidRootPart", Anchored=true };
model.Children.AddRange([humanoid,root]);
scene.Workspace.Children.Add(model);
var script=new GameScript { Source="""
    local h=workspace.Character.Humanoid
    local second
    local first
    first=h.HealthChanged:Connect(function(health)
        assert(health==80)
        second:Disconnect()
        first:Disconnect()
        print("HEALTH")
    end)
    second=h.HealthChanged:Connect(function() print("STALE_HEALTH") end)
    assert(typeof(first)=="RBXScriptConnection" and first.Connected)
    local death
    local deathSecond
    death=h.Died:Connect(function()
        deathSecond:Disconnect()
        death:Disconnect()
        print("DIED")
    end)
    deathSecond=h.Died:Connect(function() print("STALE_DIED") end)
    local state=h.StateChanged:Connect(function() end)
    local movement=h.MoveToFinished:Connect(function() end)
    local deadSignal=h.Died
    local stateSignal=h.StateChanged
    local healthSignal=h.HealthChanged
    local moveSignal=h.MoveToFinished
    print("READY")
    task.wait(.1)
    assert(not first.Connected and not second.Connected and not death.Connected and not deathSecond.Connected)
    assert(typeof(deadSignal)=="RBXScriptSignal")
    h:Destroy()
    assert(not state.Connected and not movement.Connected)
    for _,signal in ipairs({deadSignal,stateSignal,healthSignal,moveSignal}) do
        assert(signal:Connect(function() print("STALE_DESTROYED") end)==nil)
    end
    print("DESTROY_OK")
    """};
scene.Scripts.Add(script);
var logs=new List<string>();
var runtime=new LuaXRuntime(scene,output:logs.Add);
runtime.Run(script.Id);
if (!logs.SequenceEqual(["READY"])) throw new Exception(string.Join(" | ",logs));
humanoid.Health=80;
runtime.UpdateHumanoidDeaths();
humanoid.Health=0;
runtime.UpdateHumanoidDeaths();
runtime.UpdateHumanoidDeaths();
runtime.Update(.1f);
var expected=new[]{"READY","HEALTH","DIED","DESTROY_OK",$"{script.Name} finished."};
if (!logs.SequenceEqual(expected)) throw new Exception(string.Join(" | ",logs));
Console.WriteLine("Humanoid health and death signal connections and destroyed signal rejection passed.");

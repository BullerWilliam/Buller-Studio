using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var events = new SceneNode { Type = "BindableEvent", Name = "Pulse" };
var callback = new SceneNode { Type = "BindableFunction", Name = "Request" };
scene.ReplicatedStorage.Children.AddRange([events, callback]);
var logs = new List<string>();
var runtime = new LuaXRuntime(scene, output: logs.Add);
GameScript Run(string source)
{
    var script = new GameScript { Source = source };
    scene.Scripts.Add(script);
    runtime.Run(script.Id);
    return script;
}
void Require(params string[] expected)
{
    foreach (var line in expected)
        if (logs.Count(item => item == line) != 1)
            throw new Exception("Missing or duplicate " + line + ": " + string.Join(" | ", logs));
}
Run("""
    local pulse = game.ReplicatedStorage.Pulse
    assert(typeof(pulse.Event) == "RBXScriptSignal")
    local disconnected = pulse.Event:Connect(function() print("STALE") end)
    disconnected:Disconnect()
    assert(disconnected.Connected == false)
    pulse.Event:Connect(function(...)
        assert(select("#",...) == 3)
        local a,b,c = ...
        assert(a == 4 and b == nil and c == "go")
        print("EVENT_ARGS_OK")
    end)
    pulse:Fire(4,nil,"go")
    print("NONBLOCKING_FIRE_OK")
    """);
Require("EVENT_ARGS_OK", "NONBLOCKING_FIRE_OK");
if (logs.Contains("STALE") || logs.IndexOf("EVENT_ARGS_OK") <= logs.IndexOf("NONBLOCKING_FIRE_OK"))
    throw new Exception("Event dispatch order or disconnect: " + string.Join(" | ", logs));
var owner = Run("""
    local request = game.ReplicatedStorage.Request
    request.OnInvoke = function(a,b)
        task.wait(.1)
        return a+b,nil,"ready"
    end
    print("OWNER_SET_OK")
    """);
Require("OWNER_SET_OK");
Run("""
    local request = game.ReplicatedStorage.Request
    local function verify(...)
        assert(select("#",...) == 3)
        local total, absent, state = ...
        assert(total == 7 and absent == nil and state == "ready")
        print("INVOKE_TUPLE_OK")
    end
    verify(request:Invoke(2,5))
    """);
if (logs.Contains("INVOKE_TUPLE_OK")) throw new Exception("Invoke did not yield.");
runtime.Update(.05f);
if (logs.Contains("INVOKE_TUPLE_OK")) throw new Exception("Invoke resumed early.");
runtime.Update(.05f);
Require("INVOKE_TUPLE_OK");
scene.Scripts.Remove(owner);
Run("""
    local result = game.ReplicatedStorage.Request:Invoke(1,2)
    assert(result == "fresh")
    print("REPLACEMENT_RESUME_OK")
    """);
runtime.Update(.05f);
if (logs.Contains("REPLACEMENT_RESUME_OK")) throw new Exception("Removed owner remained active.");
Run("""
    game.ReplicatedStorage.Request.OnInvoke = function() return "fresh" end
    """);
runtime.Update(.05f);
Require("REPLACEMENT_RESUME_OK");
if (logs.Any(line => line.Contains("assertion failed", StringComparison.OrdinalIgnoreCase)))
    throw new Exception(string.Join(" | ", logs));
Console.WriteLine("Bindable event and function lifecycle passed.");

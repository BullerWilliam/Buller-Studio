using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
Run(scene, """
    local names = {"Workspace","Players","Teams","Lighting","SoundService","ReplicatedStorage","ReplicatedFirst","ServerScriptService","ServerStorage","StarterPack","StarterPlayer","Gui","StarterGui","Debris","CollectionService","RunService","UserInputService","ContextActionService","TweenService","HttpService","PhysicsService","PathfindingService","ProximityPromptService"}
    for _, name in ipairs(names) do
        assert(game:FindService(name) == game:GetService(name))
        assert(game.FindService(name) == game:FindService(name))
    end
    assert(game:FindService("Workspace") == workspace)
    assert(game:FindService("Part") == nil)
    assert(game:FindService("UnimplementedProbeService") == nil)
    assert(not pcall(function() game:FindService(42) end))
    assert(not pcall(function() game:GetService("UnimplementedProbeService") end))
    local storage = game:FindService("ReplicatedStorage")
    local folder = Instance.new("Folder", storage)
    folder:SetProperty("Name", "LookupProbe")
    print("SERVICE_LOOKUP_OK")
    """, "SERVICE_LOOKUP_OK");
var restored = JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(scene, GameProjectStore.JsonOptions), GameProjectStore.JsonOptions)
    ?? throw new Exception("Service project did not deserialize.");
GameProjectStore.EnsureProject(restored);
Run(restored, """
    local service = game:FindService("ReplicatedStorage")
    assert(service == game:GetService("ReplicatedStorage"))
    assert(service:FindFirstChild("LookupProbe"))
    print("SERVICE_RELOAD_OK")
    """, "SERVICE_RELOAD_OK");

static void Run(GameProject scene, string source, string sentinel)
{
    scene.Scripts.Clear();
    var script = new GameScript { Source = source };
    scene.Scripts.Add(script);
    var logs = new List<string>();
    new LuaXRuntime(scene, output: logs.Add).Run(script.Id);
    if (!logs.SequenceEqual([sentinel, $"{script.Name} finished."]))
        throw new Exception($"Expected {sentinel}:" + Environment.NewLine + string.Join(Environment.NewLine, logs));
}

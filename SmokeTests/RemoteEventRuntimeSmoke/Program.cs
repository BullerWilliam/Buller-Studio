using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
scene.Players.Children.Clear();
scene.Players.Children.AddRange([new SceneNode { Type = "Player", Name = "LocalPlayer" }, new SceneNode { Type = "Player", Name = "OtherPlayer" }]);
var script = new GameScript { Source = """
    local players = game:GetService("Players")
    local player = players.LocalPlayer
    local other = players:FindFirstChild("OtherPlayer")
    assert(player.Name == "LocalPlayer" and other.Name == "OtherPlayer")
    for _,className in ipairs({"RemoteEvent","UnreliableRemoteEvent"}) do
        local remote = Instance.new(className, game.ReplicatedStorage)
        assert(remote:IsA("BaseRemoteEvent") and typeof(remote.OnServerEvent) == "RBXScriptSignal")
        local disconnected = remote.OnClientEvent:Connect(function() print("DISCONNECTED_REMOTE") end)
        disconnected:Disconnect()
        remote.OnServerEvent:Connect(function(...)
            assert(select("#",...) == 3)
            local sender, number, absence = ...
            assert(sender == player and number == 12 and absence == nil)
            print("SERVER_OK_" .. className)
        end)
        remote.OnClientEvent:Connect(function(value)
            assert(value == "targeted" or value == "broadcast")
            print("CLIENT_" .. value .. "_" .. className)
        end)
        remote:FireServer(12,nil)
        remote:FireClient(other,"wrong target")
        remote:FireClient(player,"targeted")
        remote:FireAllClients("broadcast")
        print("FIRE_RETURNED_" .. className)
    end
    """ };
scene.Scripts.Add(script);
var logs = new List<string>();
new LuaXRuntime(scene, output: logs.Add).Run(script.Id);
foreach (var className in new[] {"RemoteEvent", "UnreliableRemoteEvent"})
{
    var fire = "FIRE_RETURNED_" + className;
    if (logs.Count(line => line == fire) != 1) throw new Exception(string.Join(" | ", logs));
    foreach (var prefix in new[] {"SERVER_OK_", "CLIENT_targeted_", "CLIENT_broadcast_"})
    {
        var line = prefix + className;
        if (logs.Count(item => item == line) != 1 || logs.IndexOf(line) <= logs.IndexOf(fire))
            throw new Exception(string.Join(" | ", logs));
    }
}
if (logs.Contains("DISCONNECTED_REMOTE") || logs.Any(line => line.Contains("assertion failed", StringComparison.OrdinalIgnoreCase)))
    throw new Exception(string.Join(" | ", logs));
Console.WriteLine("Local simulated remote event dispatch passed (no networking).");

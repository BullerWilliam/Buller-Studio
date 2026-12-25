using System.IO;
using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
scene.Players.Children.AddRange([new SceneNode { Type = "Player", Name = "LocalPlayer", Id = "local-player" }, new SceneNode { Type = "Player", Name = "OtherPlayer", Id = "other-player" }]);
var lua = new GameScript { Source = """
    local players = game:GetService("Players")
    local rf = Instance.new("RemoteFunction", workspace)
    local calls = 0
    rf.OnServerInvoke = function(...)
        assert(select("#",...)==3,"exact server arity")
        local sender,first,second=...
        calls = calls + 1
        assert(sender == players.LocalPlayer and first == "hello" and second == nil)
        return nil, "reply", false
    end
    local ok, a, b, c = pcall(function() return rf:InvokeServer("hello", nil) end)
    assert(ok and calls == 1 and a == nil and b == "reply" and c == false, "server tuple")
    rf.OnClientInvoke = function(...) assert(select("#",...)==2,"exact client arity"); local value,absence=...;assert(absence==nil);return nil,"client:" .. value,false end
    local xok, x, y, z = pcall(function() return rf:InvokeClient(players.LocalPlayer, "ping",nil) end)
    assert(xok and x == nil and y == "client:ping" and z == false, "local client tuple")
    rf.OnClientInvoke = function(value) return "replacement:" .. value end
    local rok, replacement = pcall(function() return rf:InvokeClient(players.LocalPlayer, "ping") end)
    assert(rok and replacement == "replacement:ping", "callback replacement")
    rf:SetProperty("OnClientInvoke", nil)
    assert(rf:GetProperty("OnClientInvoke") == nil, "callback removal")
    rf.OnClientInvoke = function(value) return "restored:" .. value end
    local filteredOk = pcall(function() return rf:InvokeClient(workspace, "bad") end)
    assert(not filteredOk, "non-player target rejected")
    assert(not pcall(function() rf:InvokeClient(players.OtherPlayer,"bad") end),"other player rejected")
    local clone = rf:Clone()
    assert(clone:GetProperty("OnServerInvoke") == nil and clone:GetProperty("OnClientInvoke") == nil, "callbacks do not clone")
    clone:Destroy();assert(not pcall(function() clone:InvokeServer("bad") end),"stale invocation")
    print("REMOTE_FUNCTION_EXACT_OK")
    """ };
scene.Scripts.Add(lua);
var logs = new List<string>();
new LuaXRuntime(scene, output: logs.Add).Run(lua.Id);
if (!logs.Contains("REMOTE_FUNCTION_EXACT_OK") || logs.Any(line => line.Contains("error", StringComparison.OrdinalIgnoreCase)))
    throw new Exception("Unexpected logs: " + string.Join("\\n", logs));
Console.WriteLine("REMOTE_FUNCTION_EXACT_OK");

var folder = Path.Combine(Path.GetTempPath(), "remote-function-save-" + Guid.NewGuid().ToString("N"));
scene.ProjectPath = folder;
await GameProjectStore.SaveAsync(scene);
var json = await File.ReadAllTextAsync(Path.Combine(folder, GameProjectStore.GameFileName));
using var document = JsonDocument.Parse(json);
static bool HasProperty(JsonElement element, string name)
{
    if (element.ValueKind == JsonValueKind.Object)
    {
        foreach (var property in element.EnumerateObject())
        {
            if (property.Name is "OnClientInvoke" or "OnServerInvoke") return true;
            if (HasProperty(property.Value, name)) return true;
        }
    }
    else if (element.ValueKind == JsonValueKind.Array)
        foreach (var child in element.EnumerateArray()) if (HasProperty(child, name)) return true;
    return false;
}
if (HasProperty(document.RootElement, "OnClientInvoke")) throw new Exception("callbacks were persisted");
var loaded = await GameProjectStore.LoadAsync(folder);
if (!loaded.Workspace.Children.Any(node => node.Type == "RemoteFunction")) throw new Exception("saved RemoteFunction missing");
var recheck=new GameScript {Source="""
local rf=workspace:FindFirstChildOfClass("RemoteFunction");assert(rf and rf:GetProperty("OnServerInvoke")==nil and rf:GetProperty("OnClientInvoke")==nil);print("REMOTE_FUNCTION_RUNTIME_RELOAD_OK")
"""};loaded.Scripts.Add(recheck);logs.Clear();new LuaXRuntime(loaded,output:logs.Add).Run(recheck.Id);if(!logs.Contains("REMOTE_FUNCTION_RUNTIME_RELOAD_OK"))throw new Exception(string.Join(Environment.NewLine,logs));
Directory.Delete(folder, true);
Console.WriteLine("REMOTE_FUNCTION_SAVE_OK");

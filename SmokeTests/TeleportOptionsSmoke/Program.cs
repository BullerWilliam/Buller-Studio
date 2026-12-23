using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
Run(scene, """
    local t = Instance.new("TeleportOptions", game.ReplicatedStorage)
    assert(t and t.Parent == game.ReplicatedStorage, "create and parent options")
    assert(t:IsA("TeleportOptions") and t:IsA("Instance"))
    assert(t.ServerInstanceId=="" and t.ReservedServerId=="" and t.VipServerId=="")
    assert(t.ReservedServerAccessCode=="" and not t.ShouldReserveServer and not t.ForcePublicServer)
    assert(t:GetTeleportData() == nil)
    t.ServerInstanceId = "synthetic-id"
    assert(t:GetProperty("ServerInstanceId") == "synthetic-id")
    assert(not pcall(function() t.ReservedServerId = "conflict" end))
    assert(t.ReservedServerId == "")
    t.ServerInstanceId = ""
    t:SetProperty("ForcePublicServer", true)
    assert(t.ForcePublicServer)
    assert(not pcall(function() t.ShouldReserveServer = true end))
    t.ForcePublicServer = false
    t.ReservedServerId = "local-reserved-id"
    local data = { coins=42, flags={true,false}, player={name="example",score=7}}
    t:SetTeleportData(data)
    data.player.score=100
    local actual=t:GetTeleportData()
    assert(actual.coins==42 and actual.flags[2]==false and actual.player.score==7)
    actual.player.score=999
    assert(t:GetTeleportData().player.score==7)
    local cycle={}; cycle[1]=cycle
    assert(not pcall(function() t:SetTeleportData(cycle) end))
    assert(not pcall(function() t:SetTeleportData({part=workspace}) end))
    assert(not pcall(function() t:SetTeleportData({[2]="hole"}) end))
    assert(not pcall(function() t:SetTeleportData({[1]="mixed",name="value"}) end))
    assert(t:GetTeleportData().player.score == 7)
    local clone=t:Clone()
    assert(clone.ReservedServerId=="local-reserved-id" and clone:GetTeleportData().coins==42)
    clone:SetTeleportData("new")
    assert(clone:GetTeleportData()=="new" and t:GetTeleportData().coins==42)
    clone.Name = "ClonedOptions"
    clone.Parent = game.ReplicatedStorage
    print("TELEPORT_OPTIONS_OK")
    """, "TELEPORT_OPTIONS_OK");
var restored = JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(scene, GameProjectStore.JsonOptions), GameProjectStore.JsonOptions)!;
GameProjectStore.EnsureProject(restored);
Run(restored, """
    local t = game.ReplicatedStorage.TeleportOptions
    local cloned = game.ReplicatedStorage.ClonedOptions
    assert(t.ReservedServerId=="local-reserved-id" and t:GetTeleportData().player.score==7)
    assert(cloned:GetTeleportData()=="new")
    cloned:SetTeleportData(nil)
    assert(cloned:GetTeleportData()==nil and t:GetTeleportData().coins==42)
    print("TELEPORT_OPTIONS_RELOAD_OK")
    """, "TELEPORT_OPTIONS_RELOAD_OK");

static void Run(GameProject scene, string source, string sentinel)
{
    scene.Scripts.Clear();
    var script = new GameScript { Source = source };
    scene.Scripts.Add(script);
    var logs = new List<string>();
    new LuaXRuntime(scene, output: logs.Add).Run(script.Id);
    if (!logs.SequenceEqual([sentinel, $"{script.Name} finished."]))
        throw new Exception(string.Join(Environment.NewLine, logs));
    Console.WriteLine(sentinel);
}

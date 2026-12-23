using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
Run(scene, """
    for _, className in ipairs({"DataStoreSetOptions","DataStoreIncrementOptions"}) do
        local options=Instance.new(className, game.ReplicatedStorage)
        assert(options and options.Parent==game.ReplicatedStorage, "create and parent metadata options")
        assert(options:IsA(className) and options:IsA("Instance"))
        assert(type(options:GetMetadata())=="table" and next(options:GetMetadata())==nil)
        local metadata={coins=42, active=true, region="DK", details={names={"a","b"}}}
        options:SetMetadata(metadata)
        metadata.details.names[1]="changed"
        local actual=options:GetMetadata()
        assert(actual.coins==42 and actual.active and actual.region=="DK" and actual.details.names[1]=="a")
        actual.details.names[1]="changed"
        assert(options:GetMetadata().details.names[1]=="a")
        local cycle={}; cycle.self=cycle
        assert(not pcall(function() options:SetMetadata(cycle) end))
        assert(not pcall(function() options:SetMetadata({1,2}) end))
        assert(not pcall(function() options:SetMetadata({bad=workspace}) end))
        assert(not pcall(function() options:SetMetadata(false) end))
        assert(not pcall(function() options:SetMetadata({bad=math.huge}) end))
        assert(options:GetMetadata().coins==42)
        local clone=options:Clone()
        assert(clone:GetMetadata().details.names[2]=="b")
        clone:SetMetadata({coins=17})
        assert(clone:GetMetadata().coins==17 and options:GetMetadata().coins==42)
        clone.Name=className.."Clone"
        clone.Parent=game.ReplicatedStorage
    end
    print("DATASTORE_METADATA_OPTIONS_OK")
    """, "DATASTORE_METADATA_OPTIONS_OK");
var restored = JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(scene, GameProjectStore.JsonOptions), GameProjectStore.JsonOptions)!;
GameProjectStore.EnsureProject(restored);
Run(restored, """
    for _, className in ipairs({"DataStoreSetOptions","DataStoreIncrementOptions"}) do
        local options=game.ReplicatedStorage:FindFirstChild(className)
        local clone=game.ReplicatedStorage:FindFirstChild(className.."Clone")
        assert(options:GetMetadata().details.names[2]=="b" and clone:GetMetadata().coins==17)
        clone:SetMetadata({})
        assert(next(clone:GetMetadata())==nil and options:GetMetadata().coins==42)
    end
    print("DATASTORE_METADATA_OPTIONS_RELOAD_OK")
    """, "DATASTORE_METADATA_OPTIONS_RELOAD_OK");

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

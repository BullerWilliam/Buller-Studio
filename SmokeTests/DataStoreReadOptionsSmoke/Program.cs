using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
Run(scene, """
    local get=Instance.new("DataStoreGetOptions", game.ReplicatedStorage)
    local store=Instance.new("DataStoreOptions", game.ReplicatedStorage)
    assert(get and store and get.Parent==game.ReplicatedStorage and store.Parent==game.ReplicatedStorage, "create and parent read options")
    assert(get:IsA("DataStoreGetOptions") and get:IsA("Instance") and store:IsA("DataStoreOptions") and store:IsA("Instance"))
    assert(get.UseCache==true and store.AllScopes==false)
    local changed, property = 0, 0
    get.Changed:Connect(function(name) if name=="UseCache" then changed=changed+1 end end)
    get:GetPropertyChangedSignal("UseCache"):Connect(function() property=property+1 end)
    get.UseCache=false
    get.UseCache=false
    store:SetProperty("AllScopes",true)
    assert(get:GetProperty("UseCache")==false and store.AllScopes==true and changed==1 and property==1)
    assert(not pcall(function() get.UseCache="false" end))
    assert(not pcall(function() store.AllScopes=1 end))
    assert(get.UseCache==false and store.AllScopes==true)
    local features={FeatureA=true, nested={FeatureB=false}}
    store:SetExperimentalFeatures(features)
    features.nested.FeatureB=true
    local cycle={}; cycle.self=cycle
    assert(not pcall(function() store:SetExperimentalFeatures(cycle) end))
    assert(not pcall(function() store:SetExperimentalFeatures({true}) end))
    assert(not pcall(function() store:SetExperimentalFeatures({bad=workspace}) end))
    local getClone=get:Clone()
    local storeClone=store:Clone()
    assert(getClone.UseCache==false and storeClone.AllScopes==true)
    getClone.UseCache=true
    storeClone.AllScopes=false
    storeClone:SetExperimentalFeatures({Other=true})
    assert(get.UseCache==false and store.AllScopes==true)
    getClone.Name="GetClone"; getClone.Parent=game.ReplicatedStorage
    storeClone.Name="StoreClone"; storeClone.Parent=game.ReplicatedStorage
    print("DATASTORE_READ_OPTIONS_OK")
    """, "DATASTORE_READ_OPTIONS_OK");
var restored = JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(scene, GameProjectStore.JsonOptions), GameProjectStore.JsonOptions)!;
GameProjectStore.EnsureProject(restored);
var store = restored.ReplicatedStorage.Children.Single(n => n.Name == "DataStoreOptions");
var clone = restored.ReplicatedStorage.Children.Single(n => n.Name == "StoreClone");
using var featureDoc = JsonDocument.Parse(((string?)typeof(SceneNode).GetProperty("DataStoreExperimentalFeaturesJson")?.GetValue(store))!);
using var cloneDoc = JsonDocument.Parse(((string?)typeof(SceneNode).GetProperty("DataStoreExperimentalFeaturesJson")?.GetValue(clone))!);
if (!featureDoc.RootElement.GetProperty("FeatureA").GetBoolean() ||
    featureDoc.RootElement.GetProperty("nested").GetProperty("FeatureB").GetBoolean() ||
    !cloneDoc.RootElement.GetProperty("Other").GetBoolean())
    throw new Exception("Experimental features were not copied and persisted independently.");
Run(restored, """
    local get=game.ReplicatedStorage.DataStoreGetOptions
    local store=game.ReplicatedStorage.DataStoreOptions
    assert(get.UseCache==false and store.AllScopes==true)
    assert(game.ReplicatedStorage.GetClone.UseCache==true and game.ReplicatedStorage.StoreClone.AllScopes==false)
    print("DATASTORE_READ_OPTIONS_RELOAD_OK")
    """, "DATASTORE_READ_OPTIONS_RELOAD_OK");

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

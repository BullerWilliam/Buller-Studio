using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
Run(scene, """
    local t = Instance.new("LocalizationTable", game.ReplicatedStorage)
    assert(t and t.Parent == game.ReplicatedStorage, "create and parent table")
    assert(t:IsA("LocalizationTable") and t:IsA("Instance"))
    assert(t.SourceLocaleId == "en-us")
    t.SourceLocaleId = "DA-dk"
    assert(t:GetProperty("SourceLocaleId") == "da-dk")
    t:SetProperty("SourceLocaleId", "en-gb")
    assert(t.SourceLocaleId == "en-gb")
    local entries = {{Key="hello",Source="Hello",Context="",Example="Greeting",Values={["DA-dk"]="Hej",["fr-fr"]="Bonjour"}},
      {Key="",Source="Exit",Context="Screen.Exit",Values={["da-dk"]="Udgang"}}}
    t:SetEntries(entries)
    entries[1].Values["fr-fr"] = "modified"
    local actual = t:GetEntries()
    assert(#actual == 2 and actual[1].Values["da-dk"] == "Hej" and actual[1].Values["fr-fr"] == "Bonjour")
    assert(actual[2].Context=="Screen.Exit" and actual[2].Example == "")
    actual[1].Values["fr-fr"] = "also modified"
    assert(t:GetEntries()[1].Values["fr-fr"] == "Bonjour")
    assert(not pcall(function() t:SetEntries({{Key="hello",Source="a"},{Key="hello",Source="b"}}) end))
    assert(not pcall(function() t:SetEntries({{Key="hello",Source="a",Values={["da-dk"]=4}}}) end))
    assert(not pcall(function() t:SetEntries({[2]={Key="gap",Source="a"}}) end))
    assert(#t:GetEntries() == 2)
    local cloned = t:Clone()
    assert(cloned.SourceLocaleId == "en-gb")
    cloned:RemoveTargetLocale("DA-DK")
    assert(cloned:GetEntries()[1].Values["da-dk"] == nil)
    assert(#cloned:GetEntries() == 2 and cloned:GetEntries()[2].Values["da-dk"] == nil)
    assert(t:GetEntries()[1].Values["da-dk"] == "Hej")
    cloned.Name = "ClonedLocalization"
    cloned.Parent = game.ReplicatedStorage
    print("LOCALIZATION_AUTHORING_OK")
    """, "LOCALIZATION_AUTHORING_OK");
var restored = JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(scene, GameProjectStore.JsonOptions), GameProjectStore.JsonOptions)!;
GameProjectStore.EnsureProject(restored);
Run(restored, """
    local original = game.ReplicatedStorage.LocalizationTable
    local clone = game.ReplicatedStorage.ClonedLocalization
    assert(original.SourceLocaleId == "en-gb" and clone.SourceLocaleId == "en-gb")
    assert(original:GetEntries()[1].Values["da-dk"] == "Hej")
    assert(clone:GetEntries()[1].Values["da-dk"] == nil and clone:GetEntries()[1].Values["fr-fr"] == "Bonjour")
    clone:SetEntries({})
    assert(#clone:GetEntries() == 0 and #original:GetEntries() == 2)
    print("LOCALIZATION_RELOAD_OK")
    """, "LOCALIZATION_RELOAD_OK");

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

using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
Run(scene, """
    local service=game:GetService("LocalizationService")
    assert(#service:GetTableEntries()==0)
    local first=Instance.new("LocalizationTable",service)
    first.Name="FirstTable"
    first:SetEntries({{Key="shared",Source="First",Context="",Example="Example",Values={["da-dk"]="Første"}}})
    local second=Instance.new("LocalizationTable",service)
    second.Name="SecondTable"
    second:SetEntries({{Key="shared",Source="Second",Values={["da-dk"]="Anden"}},{Key="two",Source="Two"}})
    local empty=Instance.new("LocalizationTable",service)
    empty.Name="EmptyTable"
    local outside=Instance.new("LocalizationTable",game.ReplicatedStorage)
    outside:SetEntries({{Key="outside",Source="Do not include"}})
    local function verify(entries)
        assert(#entries==3 and #entries[1]==1 and #entries[2]==2 and #entries[3]==0)
        assert(entries[1][1].Key=="shared" and entries[1][1].Source=="First" and entries[1][1].Context=="" and entries[1][1].Example=="Example")
        assert(entries[1][1].Values["da-dk"]=="Første" and entries[2][1].Values["da-dk"]=="Anden" and entries[2][2].Key=="two")
    end
    local snapshot=service:GetTableEntries()
    verify(snapshot)
    verify(service:GetTableEntries(nil))
    verify(service:GetTableEntries(workspace))
    verify(service:GetTableEntries(game))
    verify(service:GetTableEntries(game:GetService("HttpService")))
    snapshot[1][1].Values["da-dk"]="Modified"
    snapshot[2][1].Source="Modified"
    table.remove(snapshot,3)
    verify(service:GetTableEntries())
    assert(first:GetEntries()[1].Values["da-dk"]=="Første" and second:GetEntries()[1].Source=="Second")
    assert(not pcall(function() service:GetTableEntries("bad") end))
    assert(not pcall(function() service:GetTableEntries({Id=workspace.Id}) end))
    game.FakeRoot={Name="HttpService",ClassName="HttpService"}
    assert(not pcall(function() service:GetTableEntries(game.FakeRoot) end))
    assert(not pcall(function() service:GetTableEntries(Vector3.zero) end))
    assert(not pcall(function() service:GetTableEntries(workspace,workspace) end))
    local dead=Instance.new("Folder")
    dead:Destroy()
    assert(not pcall(function() service:GetTableEntries(dead) end))
    local translator=service:GetTranslatorForLocaleAsync("da-dk")
    assert(translator:FormatByKey("shared")=="Første")
    first:Destroy()
    local remaining=service:GetTableEntries()
    assert(#remaining==2 and #remaining[1]==2 and #remaining[2]==0 and remaining[1][1].Values["da-dk"]=="Anden")
    assert(translator:FormatByKey("shared")=="Anden")
    second:SetEntries({{Key="fresh",Source="Fresh",Values={["da-dk"]="Frisk"}}})
    assert(service:GetTableEntries()[1][1].Key=="fresh" and translator:FormatByKey("fresh")=="Frisk")
    print("LOCALIZATION_SERVICE_ENTRIES_OK")
    """, "LOCALIZATION_SERVICE_ENTRIES_OK");
var restored = JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(scene, GameProjectStore.JsonOptions), GameProjectStore.JsonOptions)!;
GameProjectStore.EnsureProject(restored);
Run(restored, """
    local service=game:GetService("LocalizationService")
    local entries=service:GetTableEntries()
    assert(#entries==2 and #entries[1]==1 and #entries[2]==0 and entries[1][1].Key=="fresh")
    assert(service:GetTranslatorForLocaleAsync("da-dk"):FormatByKey("fresh")=="Frisk")
    print("LOCALIZATION_SERVICE_ENTRIES_RELOAD_OK")
    """, "LOCALIZATION_SERVICE_ENTRIES_RELOAD_OK");

static void Run(GameProject scene, string source, string sentinel)
{
    scene.Scripts.Clear();
    var script = new GameScript { Source = source };
    scene.Scripts.Add(script);
    var logs = new List<string>();
    new LuaXRuntime(scene, output: logs.Add).Run(script.Id);
    if (!logs.SequenceEqual([sentinel, $"{script.Name} finished."])) throw new Exception(string.Join(Environment.NewLine, logs));
    Console.WriteLine(sentinel);
}

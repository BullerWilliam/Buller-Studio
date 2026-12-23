using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
Run(scene, """
    local t=Instance.new("LocalizationTable",game.ReplicatedStorage)
    t:SetEntries({
        {Key="hello",Source="Hello",Context="Welcome",Example="Original",Values={["da-dk"]="Hej",["fr-fr"]="Bonjour"}},
        {Key="",Source="Exit",Context="Menu",Values={["da-dk"]="Udgang",["fr-fr"]="Sortie"}},
        {Key="",Source="Exit",Context="Door",Values={["da-dk"]="Gå ud"}},
        {Key="duplicate1",Source="Ambiguous",Context="Same"},
        {Key="duplicate2",Source="Ambiguous",Context="Same"}
    })
    local translator=t:GetTranslator("da-dk")
    assert(translator:FormatByKey("hello")=="Hej")
    t:RemoveEntryValue("hello","ignored","ignored","DA-DK")
    assert(translator:FormatByKey("hello")=="Hello")
    assert(t:GetEntries()[1].Values["fr-fr"]=="Bonjour" and t:GetEntries()[1].Values["da-dk"]==nil)
    t:RemoveEntryValue("","Exit","Menu","fr-fr")
    assert(t:GetEntries()[2].Values["fr-fr"]==nil and t:GetEntries()[2].Values["da-dk"]=="Udgang")
    assert(t:GetEntries()[3].Values["da-dk"]=="Gå ud")
    t:RemoveEntryValue("missing","","","en-us")
    t:RemoveEntry("missing","","")
    assert(#t:GetEntries()==5)
    assert(not pcall(function() t:RemoveEntryValue("hello","","","invalid locale") end))
    assert(not pcall(function() t:RemoveEntryValue("hello","",nil,"da-dk") end))
    assert(not pcall(function() t:RemoveEntry("","Ambiguous","Same") end))
    assert(#t:GetEntries()==5 and t:GetEntries()[1].Example=="Original")
    t:SetEntryExample("hello","ignored","ignored","New example")
    assert(t:GetEntries()[1].Example=="New example" and t:GetEntries()[1].Source=="Hello")
    t:SetEntryExample("","Hello","Welcome","Source lookup of keyed row")
    assert(#t:GetEntries()==5 and t:GetEntries()[1].Key=="hello" and t:GetEntries()[1].Example=="Source lookup of keyed row")
    t:SetEntryExample("hello","","","New example")
    t:SetEntryExample("","Exit","Door","Door example")
    assert(t:GetEntries()[3].Example=="Door example" and t:GetEntries()[2].Example=="")
    t:SetEntryExample("new","New source","Context","New metadata")
    t:SetEntryExample("","New unkeyed","Context","Unkeyed example")
    assert(#t:GetEntries()==7 and t:GetEntries()[6].Key=="new" and t:GetEntries()[6].Example=="New metadata")
    assert(t:GetEntries()[7].Key=="" and t:GetEntries()[7].Source=="New unkeyed")
    t:SetEntryExample("new","","","Replacement")
    assert(t:GetEntries()[6].Example=="Replacement" and #t:GetEntries()==7)
    assert(not pcall(function() t:SetEntryExample("","","","invalid") end))
    assert(not pcall(function() t:SetEntryExample("hello","","",4) end))
    assert(not pcall(function() t:SetEntryExample("","Ambiguous","Same","bad") end))
    assert(#t:GetEntries()==7 and t:GetEntries()[1].Example=="New example")
    t:RemoveEntry("","Exit","Menu")
    t:RemoveEntry("duplicate1","ignored","ignored")
    assert(#t:GetEntries()==5 and t:GetEntries()[2].Source=="Exit" and t:GetEntries()[2].Context=="Door")
    t:RemoveEntry("hello","ignored","ignored")
    assert(not pcall(function() translator:FormatByKey("hello") end))
    assert(#t:GetEntries()==4)
    local clone=t:Clone()
    clone.Name="ClonedEntries"
    clone.Parent=game.ReplicatedStorage
    clone:RemoveEntry("new","","")
    clone:SetEntryExample("","Exit","Door","Clone only")
    assert(#clone:GetEntries()==3 and #t:GetEntries()==4 and t:GetEntries()[1].Example=="Door example")
    print("LOCALIZATION_ENTRY_EDITS_OK")
    """, "LOCALIZATION_ENTRY_EDITS_OK");
var restored = JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(scene, GameProjectStore.JsonOptions), GameProjectStore.JsonOptions)!;
GameProjectStore.EnsureProject(restored);
Run(restored, """
    local t=game.ReplicatedStorage.LocalizationTable
    local c=game.ReplicatedStorage.ClonedEntries
    assert(#t:GetEntries()==4 and #c:GetEntries()==3)
    assert(t:GetEntries()[1].Example=="Door example" and c:GetEntries()[1].Example=="Clone only")
    assert(t:GetEntries()[3].Key=="new" and t:GetEntries()[3].Example=="Replacement")
    print("LOCALIZATION_ENTRY_EDITS_RELOAD_OK")
    """, "LOCALIZATION_ENTRY_EDITS_RELOAD_OK");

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

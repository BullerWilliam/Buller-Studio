using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
Run(scene, """
    local t=Instance.new("LocalizationTable",game.ReplicatedStorage)
    t:SetEntries({
        {Key="hello",Source="Hello",Context="Welcome",Example="Keep",Values={["da-dk"]="Hej"}},
        {Key="occupied",Source="Other",Context="Welcome",Values={["da-dk"]="Andet"}},
        {Key="",Source="Exit",Context="Menu",Values={["da-dk"]="Udgang"}},
        {Key="",Source="Exit",Context="Door"},
        {Key="",Source="Close",Context="Menu"},
        {Key="amb1",Source="Ambiguous",Context="Same"},
        {Key="amb2",Source="Ambiguous",Context="Same"}
    })
    local danish=t:GetTranslator("da-dk")
    local english=t:GetTranslator("en-us")
    t:SetEntryContext("hello","ignored","ignored","NewPath")
    local entry=t:GetEntries()[1]
    assert(entry.Context=="NewPath" and entry.Source=="Hello" and entry.Example=="Keep" and entry.Values["da-dk"]=="Hej")
    t:SetEntrySource("hello","ignored","ignored","Hello new")
    assert(english:FormatByKey("hello")=="Hello new" and danish:FormatByKey("hello")=="Hej")
    t:SetEntryKey("hello","ignored","ignored","renamed")
    assert(not pcall(function() danish:FormatByKey("hello") end))
    assert(danish:FormatByKey("renamed")=="Hej" and english:FormatByKey("renamed")=="Hello new")
    entry=t:GetEntries()[1]
    assert(entry.Key=="renamed" and entry.Context=="NewPath" and entry.Example=="Keep")
    assert(not pcall(function() t:SetEntryKey("renamed","","","occupied") end))
    assert(not pcall(function() t:SetEntryContext("","Exit","Menu","Door") end))
    assert(not pcall(function() t:SetEntrySource("","Exit","Menu","Close") end))
    assert(not pcall(function() t:SetEntrySource("","Exit","Menu","") end))
    assert(not pcall(function() t:SetEntryContext("","Ambiguous","Same","Other") end))
    assert(not pcall(function() t:SetEntryKey("renamed","","",4) end))
    assert(#t:GetEntries()==7 and t:GetEntries()[1].Key=="renamed" and t:GetEntries()[3].Source=="Exit" and t:GetEntries()[3].Context=="Menu")
    t:SetEntryContext("","Exit","Menu","Dialog")
    t:SetEntrySource("","Exit","Dialog","Leave")
    t:SetEntryKey("","Leave","Dialog","quit")
    assert(danish:FormatByKey("quit")=="Udgang" and t:GetEntries()[3].Context=="Dialog")
    t:SetEntryKey("quit","","","")
    assert(t:GetEntries()[3].Key=="" and t:GetEntries()[3].Source=="Leave" and t:GetEntries()[3].Values["da-dk"]=="Udgang")
    t:SetEntryContext("newContext","New context source","ignored","New context")
    t:SetEntrySource("newSource","ignored","Stored context","New source")
    t:SetEntryKey("oldMissing","New key source","Stored context","newKey")
    assert(#t:GetEntries()==10 and t:GetEntries()[8].Key=="newContext" and t:GetEntries()[8].Context=="New context")
    assert(t:GetEntries()[9].Key=="newSource" and t:GetEntries()[9].Source=="New source" and t:GetEntries()[9].Context=="Stored context")
    assert(t:GetEntries()[10].Key=="newKey" and t:GetEntries()[10].Source=="New key source")
    t:SetEntrySource("","","Context","Created unkeyed")
    t:SetEntryKey("","","","keyOnly")
    assert(#t:GetEntries()==12 and t:GetEntries()[11].Source=="Created unkeyed" and t:GetEntries()[12].Key=="keyOnly")
    assert(not pcall(function() t:SetEntryKey("keyOnly","","","") end))
    assert(not pcall(function() t:SetEntryKey("absent","","","occupied") end))
    assert(not pcall(function() t:SetEntryContext("","","","invalid") end))
    assert(#t:GetEntries()==12 and t:GetEntries()[12].Key=="keyOnly")
    local clone=t:Clone()
    clone.Name="IdentityClone"
    clone.Parent=game.ReplicatedStorage
    clone:SetEntryKey("renamed","","","cloneKey")
    clone:SetEntrySource("cloneKey","","","Clone source")
    assert(clone:GetEntries()[1].Source=="Clone source" and t:GetEntries()[1].Source=="Hello new")
    print("LOCALIZATION_ENTRY_IDENTITY_OK")
    """, "LOCALIZATION_ENTRY_IDENTITY_OK");
var restored = JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(scene, GameProjectStore.JsonOptions), GameProjectStore.JsonOptions)!;
GameProjectStore.EnsureProject(restored);
Run(restored, """
    local t=game.ReplicatedStorage.LocalizationTable
    local c=game.ReplicatedStorage.IdentityClone
    assert(#t:GetEntries()==12 and #c:GetEntries()==12)
    assert(t:GetEntries()[1].Key=="renamed" and t:GetEntries()[1].Example=="Keep" and t:GetEntries()[1].Values["da-dk"]=="Hej")
    assert(c:GetEntries()[1].Key=="cloneKey" and c:GetEntries()[1].Source=="Clone source" and t:GetEntries()[1].Source=="Hello new")
    print("LOCALIZATION_ENTRY_IDENTITY_RELOAD_OK")
    """, "LOCALIZATION_ENTRY_IDENTITY_RELOAD_OK");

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

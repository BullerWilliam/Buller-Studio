using System.Text.Json;
using System.Globalization;
using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
Run(scene, """
    local service = game:GetService("LocalizationService")
    assert(service == game:FindService("LocalizationService") and service == game.LocalizationService, "assert line 8")
    assert(typeof(service)=="LocalizationService" and service:IsA("LocalizationService"), "assert line 9")
    assert(service.RobloxLocaleId=="en-us" and service.SystemLocaleId=="en-us", "assert line 10")
    assert(not pcall(function() service.RobloxLocaleId="fr-fr" end), "assert line 11")
    local t=Instance.new("LocalizationTable",service)
    assert(t.Parent==service and service:FindFirstChild("LocalizationTable")==t, "assert line 13")
    t:SetEntries({{Key="hello",Source="Hello {name}",Values={["fr"]="Bonjour {name}"}},
        {Key="exit", Source="Exit",Values={["fr"]="Sortie"}},
        {Source="Exit",Context="Workspace.Panel",Values={["fr"]="Quitter"}},
        {Key="empty",Source="Empty",Values={["fr"]=""}}})
    local panel=Instance.new("Part",workspace)
    panel.Name="Panel"
    local a=t:GetTranslator("FR")
    local b=service:GetTranslatorForLocaleAsync("fr")
    assert(typeof(a)=="Translator" and a.LocaleId=="fr" and a:IsA("Translator"), "assert line 22")
    assert(not pcall(function() a.LocaleId="da" end), "assert line 23")
    assert(a:FormatByKey("hello",{name="Sam"})=="Bonjour Sam", "assert line 24")
    assert(b:FormatByKey("hello",{name="Sam"})=="Bonjour Sam", "assert line 25")
    assert(a:FormatByKey("exit")=="Sortie" and b:Translate(panel,"Exit")=="Quitter", panel:GetFullName() .. " " .. b:Translate(panel,"Exit"))
    assert(a:FormatByKey("empty")=="" and b:Translate(workspace,"Exit")=="Sortie", "assert line 27")
    assert(b:Translate(panel,"Missing")=="Missing", "assert line 28")
    assert(t:GetTranslator("en-us"):FormatByKey("hello",{name="Sam"})=="Hello Sam", "assert line 29")
    assert(not pcall(function() b:FormatByKey("missing") end), "assert line 30")
    assert(not pcall(function() b:FormatByKey("hello") end), "assert line 31")
    assert(not pcall(function() b:Translate({},"Exit") end), "assert line 32")
    assert(not pcall(function() service:GetTranslatorForLocaleAsync("!") end), "assert line 33")
    assert(not pcall(function() Instance.new("Translator") end) or Instance.new("Translator")==nil, "assert line 34")
    local other=Instance.new("LocalizationTable",workspace)
    other:SetEntries({{Key="outside",Source="Outside",Values={fr="Dehors"}}})
    assert(other:GetTranslator("fr"):FormatByKey("outside")=="Dehors", "assert line 37")
    assert(not pcall(function() b:FormatByKey("outside") end), "assert line 38")
    assert(service:Clone()==nil, "assert line 39")
    service:SetProperty("Parent",workspace)
    assert(service.Parent~=workspace, "assert line 41")
    service:Destroy()
    assert(game:GetService("LocalizationService")==service, "assert line 43")
    print("LOCAL_TRANSLATOR_OK")
    """, "LOCAL_TRANSLATOR_OK");
var restored=JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(scene,GameProjectStore.JsonOptions),GameProjectStore.JsonOptions)!;
GameProjectStore.EnsureProject(restored);
Run(restored, """
    local service=game:GetService("LocalizationService")
    assert(service.LocalizationTable.Parent==service, "assert line 50")
    local translator=service:GetTranslatorForLocaleAsync("fr")
    assert(translator:FormatByKey("exit")=="Sortie", "assert line 52")
    assert(translator:Translate(workspace.Panel,"Exit")=="Quitter", "assert line 53")
    service.LocalizationTable:SetProperty("Parent",workspace)
    assert(not pcall(function() translator:FormatByKey("exit") end), "assert line 55")
    print("LOCAL_TRANSLATOR_RELOAD_OK")
    ""","LOCAL_TRANSLATOR_RELOAD_OK");

static void Run(GameProject scene,string source,string sentinel)
{
    scene.Scripts.Clear();
    var script=new GameScript {Source=source};
    scene.Scripts.Add(script);
    var logs=new List<string>();
    var culture=CultureInfo.CurrentUICulture;
    try
    {
        CultureInfo.CurrentUICulture=CultureInfo.GetCultureInfo("en-US");
        new LuaXRuntime(scene,output:logs.Add).Run(script.Id);
    }
    finally {CultureInfo.CurrentUICulture=culture;}
    if (!logs.SequenceEqual([sentinel,$"{script.Name} finished."])) throw new Exception(string.Join(Environment.NewLine,logs));
    Console.WriteLine(sentinel);
}

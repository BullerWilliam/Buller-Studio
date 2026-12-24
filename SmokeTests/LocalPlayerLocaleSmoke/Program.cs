using System.Globalization;
using BullerStudio.Models;
using BullerStudio.Services;
var scene=new GameProject();
var local=new SceneNode {Type="Player",Name="LocalPlayer"};
var simulated=new SceneNode {Type="Player",Name="Simulated"};
scene.Players.Children.Add(local);scene.Players.Children.Add(simulated);
var client=new SceneNode {Type="Script",Name="LocaleClient",RunContext="Client"};
scene.Workspace.Children.Add(client);
var lua=new GameScript {Id=client.Id,Name=client.Name,Source="""
    local g=game:GetService("LocalizationService")
    assert(type(g.GetTranslatorForPlayerAsync)=="function","GetTranslatorForPlayerAsync missing")
    local player=game.Players.LocalPlayer
    assert(player.LocaleId=="da-dk" and g.SystemLocaleId=="da-dk" and g.RobloxLocaleId=="en-us")
    assert(player:GetProperty("LocaleId")=="da-dk" and g:GetProperty("SystemLocaleId")=="da-dk")
    assert(not pcall(function() player.LocaleId="fr-fr" end))
    assert(not pcall(function() g.SystemLocaleId="fr-fr" end))
    local t=Instance.new("LocalizationTable",g)
    t:SetEntries({{Key="hello",Source="Hello {name}",Values={["da-dk"]="Hej {name}",["fr-fr"]="Bonjour {name}"}}})
    local translator=g:GetTranslatorForPlayerAsync(player)
    assert(typeof(translator)=="Translator" and translator.LocaleId=="da-dk")
    assert(translator:FormatByKey("hello",{name="Sam"})=="Hej Sam")
    assert(g.GetTranslatorForPlayerAsync(player):FormatByKey("hello",{name="Sam"})=="Hej Sam")
    assert(g:GetTranslatorForLocaleAsync("fr-fr"):FormatByKey("hello",{name="Sam"})=="Bonjour Sam")
    assert(game.Players.Simulated.LocaleId==nil)
    assert(not pcall(function() g:GetTranslatorForPlayerAsync(game.Players.Simulated) end))
    assert(not pcall(function() g:GetTranslatorForPlayerAsync(workspace) end))
    assert(not pcall(function() g:GetTranslatorForPlayerAsync({Id=player.Id}) end))
    assert(not pcall(function() g:GetTranslatorForPlayerAsync() end))
    print("LOCAL_PLAYER_LOCALE_OK")
    """};
scene.Scripts.Add(lua);
var logs=new List<string>();
var original=CultureInfo.CurrentUICulture;
try
{
    CultureInfo.CurrentUICulture=CultureInfo.GetCultureInfo("da-DK");
    var runtime=new LuaXRuntime(scene,output:logs.Add);
    CultureInfo.CurrentUICulture=CultureInfo.GetCultureInfo("fr-FR");
    runtime.Run(lua.Id);
}
finally {CultureInfo.CurrentUICulture=original;}
if(!logs.Contains("LOCAL_PLAYER_LOCALE_OK")) throw new Exception(string.Join(Environment.NewLine,logs));
lua.Source="""
    local g=game:GetService("LocalizationService")
    local player=game.Players.LocalPlayer
    assert(player.LocaleId=="en-us" and g.SystemLocaleId=="en-us")
    assert(g:GetTranslatorForPlayerAsync(player):FormatByKey("hello",{name="Sam"})=="Hello Sam")
    assert(game.Players.Simulated.LocaleId==nil and not pcall(function() g:GetTranslatorForPlayerAsync(game.Players.Simulated) end))
    print("LOCAL_PLAYER_LOCALE_FALLBACK_OK")
    """;
logs.Clear();
try
{
    CultureInfo.CurrentUICulture=CultureInfo.InvariantCulture;
    var runtime=new LuaXRuntime(scene,output:logs.Add);
    runtime.Run(lua.Id);
    var server=new GameScript {Source="""
        local g=game:GetService("LocalizationService")
        local player=game.Players:GetPlayerByUserId(-1)
        assert(player and g:GetTranslatorForPlayerAsync(player):FormatByKey("hello",{name="Sam"})=="Hello Sam")
        assert(not pcall(function() player:SetProperty("LocaleId","fr-fr") end))
        assert(not pcall(function() g:SetProperty("SystemLocaleId","fr-fr") end))
        player:Destroy()
        assert(not pcall(function() g:GetTranslatorForPlayerAsync(player) end))
        print("LOCAL_PLAYER_LOCALE_SERVER_REMOVAL_OK")
        """};
    scene.Scripts.Add(server);
    runtime.Run(server.Id);
}
finally {CultureInfo.CurrentUICulture=original;}
if(!logs.Contains("LOCAL_PLAYER_LOCALE_FALLBACK_OK") || !logs.Contains("LOCAL_PLAYER_LOCALE_SERVER_REMOVAL_OK")) throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LOCAL_PLAYER_LOCALE_OK");
Console.WriteLine("LOCAL_PLAYER_LOCALE_FALLBACK_OK");
Console.WriteLine("LOCAL_PLAYER_LOCALE_SERVER_REMOVAL_OK");

using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
Run(scene, """
    local holder=Instance.new("Folder",game:GetService("ReplicatedStorage")); holder.Name="Themes"
    local theme=Instance.new("StyleSheet",holder); theme.Name="Theme"
    local tokens=Instance.new("StyleSheet",holder); tokens.Name="Tokens"
    local base=Instance.new("StyleSheet",holder); base.Name="Base"
    local manual=Instance.new("StyleDerive",theme)
    assert(manual and manual.Parent==theme,"create StyleDerive")
    manual.StyleSheet=tokens; manual.Priority=7
    assert(manual.StyleSheet==tokens and manual.Priority==7 and theme:GetDerives()[1]==tokens,"manual derive")
    local rule=Instance.new("StyleRule",theme); rule.Name="Rule"; rule.Selector="Frame"
    theme:SetDerives({tokens,base})
    local all=theme:GetDerives()
    assert(#all==2 and all[1]==tokens and all[2]==base and #theme:GetStyleRules()==1,"replace derives and retain rules")
    local derives={}
    for _,child in ipairs(theme:GetChildren()) do if child:IsA("StyleDerive") then table.insert(derives,child) end end
    assert(#derives==2 and derives[1].Priority<derives[2].Priority,"real ordered derive children")
    derives[1].Priority=20
    assert(theme:GetDerives()[1]==base,"priority reorders")
    assert(not pcall(function() derives[1].StyleSheet=theme end),"direct self reject")
    assert(not pcall(function() tokens:SetDerives({theme}) end),"indirect cycle reject")
    assert(not pcall(function() theme:SetDerives({base,base}) end) and #theme:GetDerives()==2,"duplicate atomic")
    local detached=Instance.new("StyleDerive"); detached.StyleSheet=theme; detached.Parent=tokens
    assert(detached.Parent==nil,"reparent cycle reject")
    local gui=Instance.new("ScreenGui",game:GetService("StarterGui")); gui.Name="StyledGui"
    local link=Instance.new("StyleLink",gui); assert(link.Parent==gui,"create StyleLink")
    link.StyleSheet=theme
    local duplicate=Instance.new("StyleLink",gui); assert(duplicate.Parent==nil,"duplicate link rejected")
    assert(not pcall(function() link.StyleSheet=holder end),"wrong sheet type")
    local clone=holder:Clone(); clone.Name="ThemesCopy"; clone:SetProperty("Parent",holder.Parent)
    assert(clone.Theme:GetDerives()[1]==clone.Base and clone.Theme:GetDerives()[2]==clone.Tokens,"clone ref remap")
    clone.Tokens:Destroy()
    assert(#clone.Theme:GetDerives()==1 and #theme:GetDerives()==2,"destroy reference clear")
    theme:SetDerives({base})
    assert(#theme:GetDerives()==1 and theme:GetDerives()[1]==base and #theme:GetStyleRules()==1 and link.StyleSheet==theme,"replacement")
    print("STYLE_DERIVE_OK")
    """, "STYLE_DERIVE_OK");
var restored = JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(scene, GameProjectStore.JsonOptions), GameProjectStore.JsonOptions)!;
GameProjectStore.EnsureProject(restored);
Run(restored, """
    local holder=game:GetService("ReplicatedStorage").Themes
    assert(holder.Theme:GetDerives()[1]==holder.Base and #holder.Theme:GetDerives()==1 and #holder.Theme:GetStyleRules()==1,"restored derive")
    assert(game:GetService("StarterGui").StyledGui.StyleLink.StyleSheet==holder.Theme,"restored link")
    assert(holder.Parent.ThemesCopy.Theme:GetDerives()[1]==holder.Parent.ThemesCopy.Base,"restored clone")
    print("STYLE_DERIVE_RELOAD_OK")
    """, "STYLE_DERIVE_RELOAD_OK");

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

using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
Run(scene, """
    local params=Instance.new("GetTextBoundsParams",game.ReplicatedStorage)
    assert(params and params.Parent==game.ReplicatedStorage,"create and parent text bounds parameters")
    assert(params:IsA("GetTextBoundsParams") and params:IsA("Instance"))
    assert(params.Text=="" and params.Width==0 and params.RichText==false and typeof(params.Font)=="Font")
    local changed, signal=0,0
    params.Changed:Connect(function(name) if name=="Text" then changed=changed+1 end end)
    params:GetPropertyChangedSignal("Text"):Connect(function() signal=signal+1 end)
    params.Text="  <b>Hello</b> "
    params.Text="  <b>Hello</b> "
    assert(changed==1 and signal==1 and params:GetProperty("Text")=="  <b>Hello</b> ")
    params.RichText=true
    params.Size=19.5
    params:SetProperty("Width",180.25)
    local font=Font.fromName("Roboto", Enum.FontWeight.Bold, Enum.FontStyle.Italic)
    params.Font=font
    font.Bold=false
    assert(params.Font.Bold and params.Font.Style==Enum.FontStyle.Italic)
    local fetched=params.Font
    fetched.Weight=Enum.FontWeight.Thin
    assert(params.Font.Weight==Enum.FontWeight.Bold)
    assert(not pcall(function() params.Text=1 end))
    assert(not pcall(function() params.RichText="true" end))
    assert(not pcall(function() params.Width=-1 end))
    assert(not pcall(function() params.Size=math.huge end))
    assert(not pcall(function() params.Font={Family="Roboto"} end))
    assert(params.Size==19.5 and params.Width==180.25 and params.RichText)
    local cloned=params:Clone()
    cloned.Name="BoundsClone"; cloned.Parent=game.ReplicatedStorage
    cloned.Width=0
    cloned.Font=Font.fromId(1234)
    assert(params.Width==180.25 and params.Font.Bold and cloned.Font.Family=="rbxassetid://1234")
    print("TEXT_BOUNDS_PARAMS_OK")
    """, "TEXT_BOUNDS_PARAMS_OK");
var restored = JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(scene, GameProjectStore.JsonOptions), GameProjectStore.JsonOptions)!;
GameProjectStore.EnsureProject(restored);
Run(restored, """
    local params=game.ReplicatedStorage.GetTextBoundsParams
    local cloned=game.ReplicatedStorage.BoundsClone
    assert(params.Text=="  <b>Hello</b> " and params.RichText and params.Size==19.5 and params.Width==180.25)
    assert(params.Font.Weight==Enum.FontWeight.Bold and params.Font.Style==Enum.FontStyle.Italic)
    assert(cloned.Width==0 and cloned.Font.Family=="rbxassetid://1234")
    print("TEXT_BOUNDS_PARAMS_RELOAD_OK")
    """, "TEXT_BOUNDS_PARAMS_RELOAD_OK");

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

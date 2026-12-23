using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
scene.Workspace.Children.Add(new SceneNode { Type = "Camera", Name = "Camera" });
Run(scene, """
    local light = game:GetService("Lighting")
    local effect = Instance.new("ColorGradingEffect", light)
    assert(effect and effect.Parent == light, "create and parent color grading")
    assert(effect:IsA("PostEffect") and effect:IsA("ColorGradingEffect") and effect:IsA("Instance"))
    assert(effect.Enabled)
    assert(effect.TonemapperPreset == Enum.TonemapperPreset.Default)
    local changed=0
    local con=effect:GetPropertyChangedSignal("TonemapperPreset"):Connect(function() changed=changed+1 end)
    effect.TonemapperPreset=Enum.TonemapperPreset.Retro
    assert(effect:GetProperty("TonemapperPreset")==Enum.TonemapperPreset.Retro)
    effect:SetProperty("TonemapperPreset",Enum.TonemapperPreset.Retro)
    effect.TonemapperPreset="Wrong"
    effect:SetProperty("TonemapperPreset",42)
    assert(changed==1 and effect.TonemapperPreset==Enum.TonemapperPreset.Retro)
    con:Disconnect()
    effect:SetProperty("Enabled",false)
    local clone=effect:Clone()
    assert(clone.TonemapperPreset==Enum.TonemapperPreset.Retro and not clone.Enabled)
    clone.TonemapperPreset=Enum.TonemapperPreset.Default
    assert(effect.TonemapperPreset==Enum.TonemapperPreset.Retro)
    clone.Name="ColorClone"
    clone.Parent=light
    local invalid=Instance.new("ColorGradingEffect", workspace.CurrentCamera)
    assert(invalid.Parent==nil)
    print("COLOR_GRADING_OK")
    """, "COLOR_GRADING_OK");
var restored = JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(scene, GameProjectStore.JsonOptions), GameProjectStore.JsonOptions)!;
GameProjectStore.EnsureProject(restored);
Run(restored, """
    local effect=game.Lighting.ColorGradingEffect
    local clone=game.Lighting.ColorClone
    assert(effect.TonemapperPreset==Enum.TonemapperPreset.Retro and clone.TonemapperPreset==Enum.TonemapperPreset.Default)
    assert(not effect.Enabled and not clone.Enabled)
    print("COLOR_GRADING_RELOAD_OK")
    """, "COLOR_GRADING_RELOAD_OK");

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

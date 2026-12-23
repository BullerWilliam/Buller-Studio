using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
scene.Workspace.Children.Add(new SceneNode { Type = "Camera", Name = "Camera" });
Run(scene, """
    local light = game:GetService("Lighting")
    local effect = Instance.new("DepthOfFieldEffect", light)
    assert(effect and effect.Parent == light, "create and parent depth effect")
    assert(effect:IsA("PostEffect") and effect:IsA("DepthOfFieldEffect") and effect:IsA("Instance"))
    assert(effect.Enabled)
    effect.FarIntensity = .75
    effect:SetProperty("NearIntensity", .25)
    effect.FocusDistance = 35
    effect:SetProperty("InFocusRadius", 10)
    assert(math.abs(effect:GetProperty("FarIntensity")-.75)<.0001)
    assert(math.abs(effect.NearIntensity-.25)<.0001)
    assert(effect:GetProperty("FocusDistance")==35 and effect.InFocusRadius==10)
    effect.FarIntensity = 3
    effect.NearIntensity = -1
    effect:SetProperty("InFocusRadius", -2)
    assert(effect.FarIntensity == 1 and effect.NearIntensity == 0 and effect.InFocusRadius == 0)
    effect.FocusDistance = 1/0
    assert(effect.FocusDistance == 35)
    local changed=0
    local con=effect:GetPropertyChangedSignal("FocusDistance"):Connect(function() changed=changed+1 end)
    effect.FocusDistance=50
    effect:SetProperty("FocusDistance",50)
    assert(changed==1)
    con:Disconnect()
    effect.FocusDistance=75
    assert(changed==1)
    effect:SetProperty("Enabled",false)
    assert(not effect:GetProperty("Enabled"))
    local clone=effect:Clone()
    assert(clone.FocusDistance==75 and clone.FarIntensity==1 and not clone.Enabled)
    clone.FocusDistance=100
    assert(effect.FocusDistance==75)
    clone.Name="DepthClone"
    clone.Parent=light
    local camera = workspace.CurrentCamera
    local cameraEffect = Instance.new("DepthOfFieldEffect", camera)
    assert(camera and cameraEffect.Parent == camera)
    local invalid=Instance.new("DepthOfFieldEffect", workspace)
    assert(invalid.Parent==nil)
    print("DEPTH_OF_FIELD_OK")
    """, "DEPTH_OF_FIELD_OK");
var restored = JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(scene, GameProjectStore.JsonOptions), GameProjectStore.JsonOptions)!;
GameProjectStore.EnsureProject(restored);
Run(restored, """
    local effect=game.Lighting.DepthOfFieldEffect
    local clone=game.Lighting.DepthClone
    assert(effect.FocusDistance==75 and clone.FocusDistance==100)
    assert(effect.FarIntensity==1 and effect.NearIntensity==0 and effect.InFocusRadius==0 and not effect.Enabled)
    print("DEPTH_OF_FIELD_RELOAD_OK")
    """, "DEPTH_OF_FIELD_RELOAD_OK");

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

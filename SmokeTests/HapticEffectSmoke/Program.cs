using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
Run(scene, """
    local effect=Instance.new("HapticEffect", workspace)
    assert(effect and effect.Parent==workspace,"create and parent haptic effect")
    assert(effect:IsA("HapticEffect") and effect:IsA("Instance"))
    effect.Type=Enum.HapticEffectType.Custom
    assert(#effect:GetWaveformKeys()==0)
    local changed, signal=0,0
    effect.Changed:Connect(function(name) if name=="Looped" then changed=changed+1 end end)
    effect:GetPropertyChangedSignal("Looped"):Connect(function() signal=signal+1 end)
    effect.Looped=true
    effect.Looped=true
    effect.Position=Vector3.new(1,2,3)
    effect.Radius=4.5
    assert(changed==1 and signal==1 and effect.Looped and effect.Position.Z==3 and effect.Radius==4.5)
    assert(not pcall(function() effect.Looped="true" end))
    assert(not pcall(function() effect.Position={X=1,Y=2,Z=3} end))
    assert(not pcall(function() effect.Radius=-1 end))
    assert(not pcall(function() effect.Type="Invalid" end))
    local first=FloatCurveKey.new(0,0.2,Enum.KeyInterpolationMode.Linear)
    local second=FloatCurveKey.new(50,0.8,Enum.KeyInterpolationMode.Constant)
    local third=FloatCurveKey.new(100,0,Enum.KeyInterpolationMode.Linear)
    effect:SetWaveformKeys({third,first,second})
    first.Value=0.9
    local actual=effect:GetWaveformKeys()
    assert(#actual==3 and actual[1].Time==0 and actual[2].Time==50 and actual[3].Time==100)
    assert(math.abs(actual[1].Value-0.2)<0.00001 and actual[2].Interpolation==Enum.KeyInterpolationMode.Constant)
    actual[1].Value=1
    assert(math.abs(effect:GetWaveformKeys()[1].Value-0.2)<0.00001)
    assert(not pcall(function() effect:SetWaveformKeys({FloatCurveKey.new(-1,0)}) end))
    assert(not pcall(function() effect:SetWaveformKeys({FloatCurveKey.new(0,2)}) end))
    assert(not pcall(function() effect:SetWaveformKeys({[2]=first}) end))
    assert(not pcall(function() effect:SetWaveformKeys({first,first}) end))
    assert(#effect:GetWaveformKeys()==3)
    effect.Type=Enum.HapticEffectType.UIClick
    assert(not pcall(function() effect:GetWaveformKeys() end))
    assert(not pcall(function() effect:SetWaveformKeys({first}) end))
    effect.Type=Enum.HapticEffectType.Custom
    local clone=effect:Clone()
    clone.Name="EffectClone"; clone.Parent=workspace
    clone:SetWaveformKeys({})
    assert(#clone:GetWaveformKeys()==0 and #effect:GetWaveformKeys()==3)
    print("HAPTIC_EFFECT_AUTHORING_OK")
    """, "HAPTIC_EFFECT_AUTHORING_OK");
var restored = JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(scene, GameProjectStore.JsonOptions), GameProjectStore.JsonOptions)!;
GameProjectStore.EnsureProject(restored);
var effect = restored.Workspace.Children.Single(node => node.Name == "HapticEffect");
if (GameProjectStore.CanParentNode(restored,new SceneNode { Type = "Folder" },effect) ||
    !GameProjectStore.CanParentDetachedNode(new SceneNode { Type = "HapticEffect" },new SceneNode { Type = "TextButton" }) ||
    GameProjectStore.CanParentDetachedNode(new SceneNode { Type = "HapticEffect" },new SceneNode { Type = "HapticEffect" }))
    throw new Exception("Unexpected haptic effect parenting rule.");
Run(restored, """
    local effect=workspace.HapticEffect
    local clone=workspace.EffectClone
    assert(effect.Looped and effect.Position.X==1 and effect.Position.Y==2 and effect.Radius==4.5)
    assert(effect.Type==Enum.HapticEffectType.Custom and #effect:GetWaveformKeys()==3 and #clone:GetWaveformKeys()==0)
    assert(math.abs(effect:GetWaveformKeys()[2].Value-0.8)<0.00001)
    print("HAPTIC_EFFECT_RELOAD_OK")
    """, "HAPTIC_EFFECT_RELOAD_OK");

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

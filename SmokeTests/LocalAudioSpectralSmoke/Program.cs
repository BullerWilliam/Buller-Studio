using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
Run(scene,"""
    local m=Instance.new("Folder",workspace); m.Name="Effects"
    local eq=Instance.new("AudioEqualizer",m); assert(eq,"create equalizer"); eq.Name="Eq"
    local chorus=Instance.new("AudioChorus",m); assert(chorus,"create chorus"); chorus.Name="Chorus"
    local echo=Instance.new("AudioEcho",m); assert(echo,"create echo"); echo.Name="Echo"
    eq.LowGain=-20; eq.MidGain=2; eq.HighGain=12; eq.MidRange=NumberRange.new(100,30000)
    assert(eq.LowGain==-20 and eq.MidGain==2 and eq.HighGain==10 and eq.MidRange.Min==200 and eq.MidRange.Max==20000,"equalizer fields")
    chorus.Depth=.5; chorus.Mix=.75; chorus.Rate=50; chorus.Bypass=true
    assert(chorus.Depth==.5 and chorus.Mix==.75 and chorus.Rate==20 and chorus.Bypass,"chorus fields")
    echo.DelayTime=2; echo.DryLevel=-10; echo.WetLevel=-15; echo.Feedback=.5; echo.RampTime=20
    assert(echo.DelayTime==2 and echo.DryLevel==-10 and echo.WetLevel==-15 and echo.Feedback==.5 and echo.RampTime==20,"echo fields")
    local changes=0
    echo:GetPropertyChangedSignal("Feedback"):Connect(function() changes=changes+1 end)
    echo.Feedback=9; echo.Feedback=1
    assert(echo.Feedback==1 and changes==1,"clamp and dedupe")
    assert(not pcall(function() eq.MidRange=3 end) and not pcall(function() chorus.Depth="invalid" end) and not pcall(function() echo.DelayTime=0/0 end),"typed rejects")
    local w=Instance.new("Wire",m); w.Name="Wire1"
    local events=0
    chorus.WiringChanged:Connect(function(connected,pin,wire,other) if connected and pin=="Input" and wire==w and other==eq then events=events+1 end end)
    w.SourceInstance=eq; w.TargetInstance=chorus
    assert(w.Connected and events==1 and eq:GetOutputPins()[1]=="Output" and chorus:GetInputPins()[1]=="Input" and chorus:GetConnectedWires("Input")[1]==w,"first edge")
    local w2=Instance.new("Wire",m); w2.Name="Wire2"; w2.SourceInstance=chorus; w2.TargetInstance=echo
    assert(w2.Connected and echo:GetConnectedWires("Input")[1]==w2,"second edge")
    local cycle=Instance.new("Wire",m); cycle.Name="Cycle"; cycle.SourceInstance=echo; cycle.TargetInstance=eq; assert(not cycle.Connected,"cycle blocked")
    local copy=m:Clone(); copy.Name="EffectsCopy"; copy:SetProperty("Parent",workspace)
    assert(copy.Wire1.SourceInstance==copy.Eq and copy.Wire1.TargetInstance==copy.Chorus and copy.Wire1.Connected,"clone edge")
    copy.Eq.LowGain=-30; assert(eq.LowGain==-20 and copy.Eq.LowGain==-30,"independent fields")
    copy.Chorus:Destroy(); assert(not copy.Wire1.Connected and copy.Wire1.TargetInstance==nil,"cleanup")
    print("LOCAL_AUDIO_SPECTRAL_OK")
    ""","LOCAL_AUDIO_SPECTRAL_OK");
var restored=JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(scene,GameProjectStore.JsonOptions),GameProjectStore.JsonOptions)!;
GameProjectStore.EnsureProject(restored);
Run(restored,"""
    local e=workspace.Effects
    assert(e.Eq.LowGain==-20 and e.Eq.MidRange.Max==20000 and e.Chorus.Bypass and e.Chorus.Rate==20 and e.Echo.Feedback==1 and e.Echo.RampTime==20,"reload fields")
    assert(e.Wire1.Connected and e.Wire2.Connected and not e.Cycle.Connected and workspace.EffectsCopy.Wire1.TargetInstance==nil,"reload graph")
    print("LOCAL_AUDIO_SPECTRAL_RELOAD_OK")
    ""","LOCAL_AUDIO_SPECTRAL_RELOAD_OK");
static void Run(GameProject scene,string source,string sentinel)
{
    scene.Scripts.Clear();
    var script=new GameScript { Source=source };
    scene.Scripts.Add(script);
    var logs=new List<string>();
    new LuaXRuntime(scene, output: logs.Add).Run(script.Id);
    if (!logs.SequenceEqual([sentinel,$"{script.Name} finished."])) throw new Exception(string.Join(Environment.NewLine,logs));
    Console.WriteLine(sentinel);
}

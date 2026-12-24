using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
Run(scene,"""
    local m=Instance.new("Folder",workspace); m.Name="Modulation"
    local f=Instance.new("AudioFlanger",m); assert(f,"create flanger"); f.Name="Flanger"
    local p=Instance.new("AudioPitchShifter",m); assert(p,"create pitch shifter"); p.Name="Pitch"
    local r=Instance.new("AudioReverb",m); assert(r,"create reverb"); r.Name="Reverb"
    local t=Instance.new("AudioTremolo",m); assert(t,"create tremolo"); t.Name="Tremolo"
    local function near(x,y) return math.abs(x-y)<0.0001 end
    f.Depth=0; f.Mix=2; f.Rate=-1
    assert(near(f.Depth,.01) and f.Mix==1 and f.Rate==0,"flanger bounds")
    f.Depth=.25; f.Mix=.5; f.Rate=5
    p.Pitch=100; assert(p.Pitch==2,"pitch bound")
    p.Pitch=1.5; p.WindowSize=Enum.AudioWindowSize.Large
    r.DecayRatio=.5; r.DecayTime=2; r.Density=.75; r.Diffusion=.5
    r.DryLevel=-10; r.EarlyDelayTime=.125; r.HighCutFrequency=10000; r.LateDelayTime=.05
    r.LowShelfFrequency=200; r.LowShelfGain=-6; r.ReferenceFrequency=5000; r.WetLevel=-15
    assert(near(r.DecayRatio,.5) and r.DecayTime==2 and near(r.Density,.75) and near(r.Diffusion,.5) and r.DryLevel==-10 and near(r.EarlyDelayTime,.125),"reverb first fields")
    assert(r.HighCutFrequency==10000 and near(r.LateDelayTime,.05) and r.LowShelfFrequency==200 and r.LowShelfGain==-6 and r.ReferenceFrequency==5000 and r.WetLevel==-15,"reverb remaining fields")
    t.Depth=.5; t.Duty=.25; t.Frequency=10; t.Shape=.3; t.Skew=-.75; t.Square=.9
    assert(t.Depth==.5 and t.Duty==.25 and t.Frequency==10 and near(t.Shape,.3) and near(t.Skew,-.75) and near(t.Square,.9),"tremolo fields")
    t.Skew=-20; t.Square=5; r.DecayTime=100; r.LowShelfGain=-99; r.HighCutFrequency=99999
    assert(t.Skew==-1 and t.Square==1 and r.DecayTime==20 and r.LowShelfGain==-36 and r.HighCutFrequency==20000,"range clamps")
    local count=0; p:GetPropertyChangedSignal("WindowSize"):Connect(function() count=count+1 end)
    p.WindowSize=Enum.AudioWindowSize.Small; p.WindowSize=Enum.AudioWindowSize.Small
    assert(count==1 and not pcall(function() p.WindowSize="Huge" end),"window enum")
    assert(not pcall(function() t.Depth="wrong" end) and not pcall(function() f.Rate=math.huge end),"invalid numbers")
    local effects={f,p,r,t}; local wires={}
    for i,e in ipairs(effects) do
        assert(e:GetInputPins()[1]=="Input" and #e:GetInputPins()==1 and e:GetOutputPins()[1]=="Output" and #e:GetOutputPins()==1,"pin topology")
        e.Bypass=true; assert(e.Bypass); e.Bypass=false
    end
    local events=0
    p.WiringChanged:Connect(function(connected,pin,wire,other)
        if connected then assert(pin=="Input" and other==f or pin=="Output" and other==r) end
        events=events+1
    end)
    for i=1,3 do
        local w=Instance.new("Wire",effects[i+1]); w.Name="Wire"..i
        w.SourceInstance=effects[i]; w.TargetInstance=effects[i+1]
        assert(w.Connected and effects[i]:GetConnectedWires("Output")[1]==w and effects[i+1]:GetConnectedWires("Input")[1]==w,"connected")
        wires[i]=w
    end
    assert(events==2,"wiring events")
    local loop=Instance.new("Wire",m); loop.SourceInstance=t; loop.TargetInstance=f
    assert(not loop.Connected,"cycle")
    local c=m:Clone(); c.Name="ModulationCopy"; c:SetProperty("Parent",workspace)
    assert(c.Pitch.Wire1.SourceInstance==c.Flanger and c.Reverb.Wire2.Connected and c.Tremolo.Wire3.TargetInstance==c.Tremolo,"clone refs")
    c.Flanger.Mix=.75; c.Pitch:Destroy()
    assert(f.Mix==.5 and not c.Reverb.Wire2.Connected and c.Reverb.Wire2.SourceInstance==nil,"clone independence and cleanup")
    print("LOCAL_AUDIO_MODULATION_OK")
    ""","LOCAL_AUDIO_MODULATION_OK");
var restored=JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(scene,GameProjectStore.JsonOptions),GameProjectStore.JsonOptions)!;
GameProjectStore.EnsureProject(restored);
Run(restored,"""
    local m=workspace.Modulation
    assert(m.Flanger.Depth==.25 and m.Flanger.Mix==.5 and m.Pitch.Pitch==1.5 and m.Pitch.WindowSize=="Small","reload flanger pitch")
    assert(m.Reverb.DecayTime==20 and m.Reverb.LowShelfGain==-36 and m.Reverb.HighCutFrequency==20000 and m.Tremolo.Skew==-1 and m.Tremolo.Square==1,"reload reverb tremolo")
    assert(m.Pitch.Wire1.Connected and m.Reverb.Wire2.Connected and m.Tremolo.Wire3.Connected and not workspace.ModulationCopy.Reverb.Wire2.Connected,"reload wires")
    print("LOCAL_AUDIO_MODULATION_RELOAD_OK")
    ""","LOCAL_AUDIO_MODULATION_RELOAD_OK");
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

using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
scene.Players.Children.Add(new SceneNode { Type="Player", Name="LocalPlayer" });
Run(scene,"""
    local m=Instance.new("Folder",workspace); m.Name="Filters"
    local f=Instance.new("AudioFilter",m); assert(f,"create filter"); f.Name="Filter"
    local d=Instance.new("AudioDeviceOutput",m); assert(d,"create output"); d.Name="Output"
    f.Frequency=1000; f.Q=math.sqrt(2)/2; f.FilterType=Enum.AudioFilterType.Lowpass12dB
    assert(math.abs(f:GetGainAt(1000)+3.0103)<.001 and f:GetGainAt(10)>-.001 and f:GetGainAt(10000)<-39,"lowpass magnitude")
    f.FilterType=Enum.AudioFilterType.Lowpass24dB
    assert(math.abs(f:GetGainAt(1000)+6.0206)<.002,"cascade")
    f.FilterType=Enum.AudioFilterType.Lowpass6dB
    assert(math.abs(f:GetGainAt(1000)+3.0103)<.001 and f:GetGainAt(10000)>-21,"first order")
    f.FilterType=Enum.AudioFilterType.Lowpass48dB
    assert(math.abs(f:GetGainAt(1000)+12.0412)<.004 and f:GetGainAt(10000)<-150,"four stages")
    f.FilterType=Enum.AudioFilterType.Highpass24dB
    assert(math.abs(f:GetGainAt(1000)+6.0206)<.002,"highpass cascade")
    f.FilterType=Enum.AudioFilterType.Highpass48dB
    assert(math.abs(f:GetGainAt(1000)+12.0412)<.004,"highpass four stages")
    f.FilterType=Enum.AudioFilterType.Highpass12dB
    assert(f:GetGainAt(10)<-79 and f:GetGainAt(10000)>-.001,"highpass magnitude")
    f.FilterType=Enum.AudioFilterType.Peak; f.Gain=12
    assert(math.abs(f:GetGainAt(1000)-12)<.001,"peak gain")
    f.FilterType=Enum.AudioFilterType.LowShelf
    assert(math.abs(f:GetGainAt(0)-12)<.001 and math.abs(f:GetGainAt(100000))<.01,"low shelf")
    f.FilterType=Enum.AudioFilterType.HighShelf
    assert(math.abs(f:GetGainAt(0))<.001 and math.abs(f:GetGainAt(100000)-12)<.01,"high shelf")
    f.FilterType=Enum.AudioFilterType.Notch; assert(f:GetGainAt(1000)<-100,"notch")
    f.FilterType=Enum.AudioFilterType.Bandpass; assert(math.abs(f:GetGainAt(1000))<.001,"bandpass")
    f.Bypass=true; assert(f:GetGainAt(1000)==0,"bypass"); f.Bypass=false
    f.Frequency=100000; f.Q=20; f.Gain=-50
    assert(f.Frequency==22000 and f.Q==10 and f.Gain==-30,"documented clamps")
    local changes=0; f:GetPropertyChangedSignal("FilterType"):Connect(function() changes=changes+1 end)
    f.FilterType=Enum.AudioFilterType.Peak; f.FilterType=Enum.AudioFilterType.Peak
    assert(changes==1 and not pcall(function() f.FilterType="bad" end) and not pcall(function() f:GetGainAt(-1) end),"typed rejects")
    local pl=game:GetService("Players").LocalPlayer
    assert(pl~=nil,"local player")
    d.Player=pl; assert(d.Player==pl and not pcall(function() d.Player=m end),"typed output player")
    assert(#d:GetOutputPins()==0 and d:GetInputPins()[1]=="Input","sink pins")
    local w=Instance.new("Wire",d); w.Name="OutputWire"; w.SourceInstance=f; w.TargetInstance=d
    assert(w.Connected and d:GetConnectedWires("Input")[1]==w,"connected sink")
    local reverse=Instance.new("Wire",m); reverse.SourceInstance=d; reverse.TargetInstance=f; assert(not reverse.Connected,"sink cannot source")
    local copy=m:Clone(); copy.Name="FiltersCopy"; copy:SetProperty("Parent",workspace)
    assert(copy.Output.OutputWire.Connected and copy.Output.OutputWire.SourceInstance==copy.Filter and copy.Output.Player==pl,"clone graph")
    copy.Filter.Gain=5; copy.Output.Player=nil
    assert(f.Gain==-30 and d.Player==pl,"independent copy")
    print("LOCAL_AUDIO_FILTER_OK")
    ""","LOCAL_AUDIO_FILTER_OK");
var restored=JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(scene,GameProjectStore.JsonOptions),GameProjectStore.JsonOptions)!;
GameProjectStore.EnsureProject(restored);
Run(restored,"""
    local m=workspace.Filters; local f=m.Filter
    assert(f.FilterType=="Peak" and f.Gain==-30 and f.Frequency==22000 and f.Q==10 and math.abs(f:GetGainAt(22000)+30)<.001,"reload response")
    assert(m.Output.OutputWire.Connected and m.Output.Player==game:GetService("Players").LocalPlayer and workspace.FiltersCopy.Output.Player==nil,"reload graph")
    print("LOCAL_AUDIO_FILTER_RELOAD_OK")
    ""","LOCAL_AUDIO_FILTER_RELOAD_OK");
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

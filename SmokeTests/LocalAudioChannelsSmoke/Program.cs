using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
Run(scene,"""
    local f=Instance.new("Folder",workspace); f.Name="Channels"
    local s=Instance.new("AudioChannelSplitter",f); assert(s,"create splitter"); s.Name="Splitter"
    local m=Instance.new("AudioChannelMixer",f); assert(m,"create mixer"); m.Name="Mixer"
    s.Layout=Enum.AudioChannelLayout.Quad; m.Layout=Enum.AudioChannelLayout.Surround_7_1_4
    assert(s.Layout=="Quad" and m.Layout=="Surround_7_1_4","layouts")
    assert(#s:GetInputPins()==1 and s:GetInputPins()[1]=="Input" and #m:GetOutputPins()==1 and m:GetOutputPins()[1]=="Output","main pins")
    assert(#s:GetOutputPins()==13 and #m:GetInputPins()==13,"named pins")
    local expected={"Left","Right","Center","Sub","SurroundLeft","SurroundRight","BackLeft","BackRight","TopLeft","TopRight","TopBackLeft","TopBackRight"}
    for _,pin in ipairs(expected) do
        assert(table.find(s:GetOutputPins(),pin) and table.find(m:GetInputPins(),pin),"missing pin "..pin)
    end
    local pins=s:GetOutputPins(); pins[1]="evil"
    assert(s:GetOutputPins()[1]=="Output","snapshot")
    local w=Instance.new("Wire",f); w.Name="Wire"
    w.SourceName="Left"; w.TargetName="Right"
    local events={}
    s.WiringChanged:Connect(function(connected,pin,wire,other) if wire==w and other==m then table.insert(events,{connected,pin}) end end)
    w.SourceInstance=s; w.TargetInstance=m
    assert(w.Connected and #events==1 and events[1][1] and events[1][2]=="Left","custom edge")
    w.SourceName="TopLeft"
    assert(w.Connected and #events==3 and not events[2][1] and events[2][2]=="Left" and events[3][1] and events[3][2]=="TopLeft","pin migration")
    assert(#s:GetConnectedWires("Left")==0 and s:GetConnectedWires("TopLeft")[1]==w and m:GetConnectedWires("Right")[1]==w,"edge queries")
    w.TargetName="Bad"; assert(not w.Connected,"invalid pin")
    w.TargetName="TopRight"; assert(w.Connected,"valid named pin")
    local a=Instance.new("Wire",f); a.Name="Cycle"; a.SourceInstance=m; a.TargetInstance=s; assert(not a.Connected,"cycle")
    local changes=0
    m:GetPropertyChangedSignal("Layout"):Connect(function() changes=changes+1 end)
    m.Layout=Enum.AudioChannelLayout.Mono; m.Layout=Enum.AudioChannelLayout.Mono
    assert(changes==1 and w.Connected and #m:GetInputPins()==13,"layout changes authored routing, pins remain valid")
    assert(not pcall(function() m.Layout="bad" end),"typed layout")
    local copy=f:Clone(); copy.Name="ChannelsCopy"; copy:SetProperty("Parent",workspace)
    assert(copy.Wire.SourceInstance==copy.Splitter and copy.Wire.TargetInstance==copy.Mixer and copy.Wire.Connected,"clone graph")
    copy.Splitter.Layout=Enum.AudioChannelLayout.Stereo
    assert(s.Layout=="Quad","independence")
    copy.Mixer:Destroy(); assert(copy.Wire.TargetInstance==nil and not copy.Wire.Connected,"cleanup")
    print("LOCAL_AUDIO_CHANNELS_OK")
    ""","LOCAL_AUDIO_CHANNELS_OK");
var restored=JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(scene,GameProjectStore.JsonOptions),GameProjectStore.JsonOptions)!;
GameProjectStore.EnsureProject(restored);
Run(restored,"""
    local c=workspace.Channels
    assert(c.Splitter.Layout=="Quad" and c.Mixer.Layout=="Mono" and c.Wire.SourceName=="TopLeft" and c.Wire.TargetName=="TopRight" and c.Wire.Connected and not c.Cycle.Connected,"reload")
    assert(workspace.ChannelsCopy.Splitter.Layout=="Stereo" and not workspace.ChannelsCopy.Wire.Connected,"clone reload")
    print("LOCAL_AUDIO_CHANNELS_RELOAD_OK")
    ""","LOCAL_AUDIO_CHANNELS_RELOAD_OK");
var expectedCounts=new[]{1,2,4,5,6,8,12};
for (int i=0;i<LocalAudioGraphData.Layouts.Length;i++)
{
    var channels=LocalAudioGraphData.LayoutChannels(LocalAudioGraphData.Layouts[i]);
    if (channels.Length!=expectedCounts[i] || channels.Distinct().Count()!=channels.Length)
        throw new Exception("Incorrect layout channel count.");
}
if (!LocalAudioGraphData.LayoutChannels("Quad").SequenceEqual(new[]{"Left","Right","BackLeft","BackRight"}) ||
    !LocalAudioGraphData.LayoutChannels("Surround_5_1").Contains("Sub") ||
    LocalAudioGraphData.LayoutChannels("Surround_5_1").Contains("SurroundLeft"))
    throw new Exception("Incorrect channel mapping.");
Console.WriteLine("LOCAL_AUDIO_LAYOUT_MAP_OK");
var hierarchy = new GameProject();
GameProjectStore.EnsureProject(hierarchy);
foreach (var type in new[] { "AudioFader", "AudioDistortion", "AudioGate", "AudioLimiter", "AudioCompressor", "AudioEqualizer", "AudioChorus", "AudioEcho", "AudioChannelMixer", "AudioChannelSplitter" })
{
    var parent = new SceneNode { Id = Guid.NewGuid().ToString(), Type = type, Name = type };
    hierarchy.Workspace.Children.Add(parent);
    if (!GameProjectStore.CanParentNode(hierarchy, new SceneNode { Id = Guid.NewGuid().ToString(), Type = "Wire", Name = "Wire" }, parent)
        || GameProjectStore.CanParentNode(hierarchy, new SceneNode { Id = Guid.NewGuid().ToString(), Type = "Part", Name = "Part" }, parent))
        throw new Exception("Audio graph parenting mismatch: " + type);
}
Console.WriteLine("LOCAL_AUDIO_GRAPH_PARENTING_OK");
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

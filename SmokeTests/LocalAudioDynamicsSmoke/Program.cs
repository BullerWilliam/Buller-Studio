using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
Run(scene, """
    local holder=Instance.new("Folder",workspace); holder.Name="Dynamics"
    local g=Instance.new("AudioGate",holder); assert(g,"create AudioGate"); g.Name="Gate"
    local c=Instance.new("AudioCompressor",holder); assert(c,"create AudioCompressor"); c.Name="Comp"
    local l=Instance.new("AudioLimiter",holder); assert(l,"create AudioLimiter"); l.Name="Limiter"
    assert(g.Threshold.Min==-36 and g.Threshold.Max==-24 and typeof(g.Threshold)=="NumberRange","gate default range")
    local changes=0
    g:GetPropertyChangedSignal("Threshold"):Connect(function() changes=changes+1 end)
    g.Threshold=NumberRange.new(-45,-20)
    g.Threshold=NumberRange.new(-45,-20)
    assert(changes==1 and g.Threshold.Min==-45 and g.Threshold.Max==-20,"gate range signal")
    g.Attack=.125; g.Release=.75; g.Bypass=true
    c.Attack=.25; c.Release=.5; c.Threshold=-24; c.Ratio=4; c.MakeupGain=3; c.Bypass=true
    l.Release=.125; l.MaxLevel=-6; l.Bypass=true
    assert(g.Attack==.125 and g.Release==.75 and g.Bypass,"gate properties")
    assert(c.Attack==.25 and c.Release==.5 and c.Threshold==-24 and c.Ratio==4 and c.MakeupGain==3 and c.Bypass,"compressor properties")
    assert(l.Release==.125 and l.MaxLevel==-6 and l.Bypass,"limiter properties")
    assert(not pcall(function() g.Threshold={} end) and not pcall(function() c.Ratio="four" end) and not pcall(function() l.Release=math.huge end),"reject wrong values")
    g.Threshold=NumberRange.new(-100,40)
    c.Ratio=100; l.MaxLevel=-20
    assert(g.Threshold.Min==-80 and g.Threshold.Max==30 and c.Ratio==50 and l.MaxLevel==-12,"documented bounds")
    g.Threshold=NumberRange.new(-45,-20); c.Ratio=4; l.MaxLevel=-6
    assert(g:GetInputPins()[1]=="Input" and l:GetOutputPins()[1]=="Output","gate limiter pins")
    local pins=c:GetInputPins()
    assert(#pins==2 and pins[1]=="Input" and pins[2]=="Sidechain" and c:GetOutputPins()[1]=="Output","compressor pins"); pins[2]="bad"
    assert(c:GetInputPins()[2]=="Sidechain","pin snapshot")
    local wire=Instance.new("Wire",holder); wire.Name="GateComp"
    local sc=Instance.new("Wire",holder); sc.Name="Side"
    local endWire=Instance.new("Wire",holder); endWire.Name="CompLimiter"
    local f=Instance.new("AudioFader",holder); f.Name="SideSource"
    local events={}
    c.WiringChanged:Connect(function(connected,pin,w,other)
        if w==sc then table.insert(events,{connected,pin,other}) end
    end)
    wire.SourceInstance=g; wire.TargetInstance=c
    sc.SourceInstance=f; sc.TargetName="Sidechain"; sc.TargetInstance=c
    endWire.SourceInstance=c; endWire.TargetInstance=l
    assert(wire.Connected and sc.Connected and endWire.Connected,"three graph connections")
    assert(c:GetConnectedWires("Input")[1]==wire and c:GetConnectedWires("Sidechain")[1]==sc and c:GetConnectedWires("Output")[1]==endWire,"per-pin lookup")
    assert(#events==1 and events[1][1] and events[1][2]=="Sidechain" and events[1][3]==f,"sidechain event")
    sc.TargetName="Input"
    assert(sc.Connected and #events==3 and not events[2][1] and events[2][2]=="Sidechain" and events[3][1] and events[3][2]=="Input","pin migration events")
    sc.TargetName="Sidechain"
    assert(sc.Connected and #events==5 and not events[4][1] and events[4][2]=="Input" and events[5][1] and events[5][2]=="Sidechain","migration back")
    local cycle=Instance.new("Wire",holder); cycle.Name="Cycle"; cycle.SourceInstance=l; cycle.TargetInstance=g
    assert(not cycle.Connected,"cycle blocked")
    local copy=holder:Clone(); copy.Name="DynamicsCopy"; copy.Parent=workspace
    assert(copy.GateComp.TargetInstance==copy.Comp and copy.Side.TargetInstance==copy.Comp and copy.Side.TargetName=="Sidechain" and copy.Side.Connected,"cloned graph")
    copy.Comp.Ratio=8; copy.Gate.Threshold=NumberRange.new(-10,-5)
    assert(c.Ratio==4 and g.Threshold.Min==-45,"independent clone")
    copy.SideSource:Destroy(); assert(copy.Side.SourceInstance==nil and not copy.Side.Connected and sc.Connected,"clone source destruction")
    print("LOCAL_AUDIO_DYNAMICS_OK")
    ""","LOCAL_AUDIO_DYNAMICS_OK");
var restored=JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(scene,GameProjectStore.JsonOptions),GameProjectStore.JsonOptions)!;
GameProjectStore.EnsureProject(restored);
Run(restored,"""
    local d=workspace.Dynamics
    assert(d.Gate.Threshold.Min==-45 and d.Gate.Bypass and d.Gate.Attack==.125,"restored gate")
    assert(d.Comp.Ratio==4 and d.Comp.Threshold==-24 and d.Comp.MakeupGain==3 and d.Comp.Release==.5,"restored compressor")
    assert(d.Limiter.MaxLevel==-6 and d.Limiter.Release==.125 and d.Limiter.Bypass,"restored limiter")
    assert(d.Side.Connected and d.Comp:GetConnectedWires("Sidechain")[1]==d.Side and not d.Cycle.Connected,"restored pins and cycle")
    assert(workspace.DynamicsCopy.Comp.Ratio==8 and workspace.DynamicsCopy.Side.SourceInstance==nil,"restored clone")
    print("LOCAL_AUDIO_DYNAMICS_RELOAD_OK")
    ""","LOCAL_AUDIO_DYNAMICS_RELOAD_OK");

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

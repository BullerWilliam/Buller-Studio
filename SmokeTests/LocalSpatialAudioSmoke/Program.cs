using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
Run(scene,"""
    local m=Instance.new("Model",workspace); m.Name="Spatial"
    local p=Instance.new("Part",m); p.Name="Origin"; p.Position=Vector3.new(0,0,0)
    local q=Instance.new("Part",m); q.Name="Remote"; q.Position=Vector3.new(0,0,-10)
    local e=Instance.new("AudioEmitter",p); assert(e,"create emitter"); e.Name="Emitter"
    local l=Instance.new("AudioListener",q); assert(l,"create listener"); l.Name="Listener"
    e.AudioInteractionGroup="test"; l.AudioInteractionGroup="test"
    e.AcousticSimulationEnabled=false; l.AcousticSimulationEnabled=true
    e:SetDistanceAttenuation({[0]=1,[20]=0})
    e:SetAngleAttenuation({[0]=1,[180]=0})
    l:SetDistanceAttenuation({[0]=1,[20]=.5})
    l:SetAngleAttenuation({[0]=1,[180]=.5})
    assert(math.abs(e:GetAudibilityFor(l)-.1875)<.00001 and math.abs(l:GetAudibilityFor(e)-.1875)<.00001,"product interpolation")
    local curve=e:GetDistanceAttenuation(); curve[20]=1
    assert(e:GetDistanceAttenuation()[20]==0,"curve snapshot")
    assert(not pcall(function() e:SetAngleAttenuation({[181]=1}) end) and not pcall(function() e:SetDistanceAttenuation({[10]="bad"}) end),"invalid curves")
    assert(e:GetAngleAttenuation()[180]==0 and e:GetDistanceAttenuation()[20]==0,"atomic rejection")
    assert(e:GetInteractingListeners()[1]==l and l:GetInteractingEmitters()[1]==e,"matching group")
    l.AudioInteractionGroup="other"; assert(e:GetAudibilityFor(l)==0 and #e:GetInteractingListeners()==0,"group separation"); l.AudioInteractionGroup="test"
    e.DistanceAttenuationBounds=NumberRange.new(0,20); e.DistanceAttenuationMode=Enum.DistanceAttenuationMode.LinearSquared
    assert(math.abs(e:GetAudibilityFor(l)-.09375)<.00001,"local preset")
    e.DistanceAttenuationMode=Enum.DistanceAttenuationMode.Custom
    assert(#e:GetOutputPins()==0 and e:GetInputPins()[1]=="Input" and #l:GetInputPins()==0 and l:GetOutputPins()[1]=="Output","directed pins")
    local f=Instance.new("AudioFader",m); f.Name="Fader"
    local a=Instance.new("Wire",e); a.Name="In"; a.SourceInstance=f; a.TargetInstance=e; assert(a.Connected,"emitter input")
    local b=Instance.new("Wire",l); b.Name="Out"; b.SourceInstance=l; b.TargetInstance=f; assert(b.Connected,"listener output")
    local invalid=Instance.new("Wire",m); invalid.SourceInstance=e; invalid.TargetInstance=l; assert(not invalid.Connected,"invalid directions")
    l.PositionType=Enum.ListenerPositionType.Instance; l.PositionInstance=p
    assert(l.PositionInstance==p and l:GetAudibilityFor(e)==1,"position override")
    l.PositionType=Enum.ListenerPositionType.Parent
    local c=m:Clone(); c.Name="SpatialCopy"; c:SetProperty("Parent",workspace)
    assert(c.Remote.Listener.PositionInstance==c.Origin and c.Origin.Emitter.In.Connected and c.Remote.Listener.Out.Connected,"clone remap")
    c.Origin:Destroy(); assert(c.Remote.Listener.PositionInstance==nil,"cleanup")
    print("LOCAL_SPATIAL_AUDIO_OK")
    ""","LOCAL_SPATIAL_AUDIO_OK");
var restored=JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(scene,GameProjectStore.JsonOptions),GameProjectStore.JsonOptions)!;
GameProjectStore.EnsureProject(restored);
Run(restored,"""
    local m=workspace.Spatial; local e=m.Origin.Emitter; local l=m.Remote.Listener
    assert(e.AudioInteractionGroup=="test" and l.AudioInteractionGroup=="test" and l.AcousticSimulationEnabled and not e.AcousticSimulationEnabled and l.PositionInstance==m.Origin,"reload props")
    assert(e:GetDistanceAttenuation()[20]==0 and math.abs(e:GetAudibilityFor(l)-.1875)<.00001 and e.In.Connected and l.Out.Connected,"reload geometry and graph")
    print("LOCAL_SPATIAL_AUDIO_RELOAD_OK")
    ""","LOCAL_SPATIAL_AUDIO_RELOAD_OK");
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

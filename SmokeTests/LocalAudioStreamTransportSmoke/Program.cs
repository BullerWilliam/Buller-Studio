using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
var lua=new GameScript {Source="""
    local m=Instance.new("Folder",workspace); m.Name="StreamGraph"
    local w=Instance.new("AudioStreamWriter",m); assert(w,"create stream writer"); w.Name="Writer"
    local r=Instance.new("AudioStreamReader",m); assert(r,"create stream reader"); r.Name="Reader"
    assert(w.SampleFormat==Enum.AudioSampleFormat.Float32 and r.SampleRate==48000,"fixed format")
    assert(#w:GetInputPins()==0 and w:GetOutputPins()[1]=="Output" and r:GetInputPins()[1]=="Input" and #r:GetOutputPins()==0,"endpoint pins")
    assert(not pcall(function() r.SampleRate=100 end) and not pcall(function() w.SampleFormat="bad" end),"readonly format")
    w.Layout=Enum.AudioChannelLayout.Stereo; r.Layout=Enum.AudioChannelLayout.Stereo
    w.WindowSize=Enum.AudioWindowSize.Small; r.WindowSize=Enum.AudioWindowSize.Small
    local wire=Instance.new("Wire",r); wire.Name="Wire"; wire.SourceInstance=w; wire.TargetInstance=r
    assert(wire.Connected and w:GetConnectedWires("Output")[1]==wire and r:GetConnectedWires("Input")[1]==wire,"wire")
    local left=buffer.create(16); local right=buffer.create(16)
    buffer.writef32(left,0,.125); buffer.writef32(left,4,-.5);buffer.writef32(left,8,.75);buffer.writef32(left,12,-.25)
    buffer.writef32(right,0,-.125);buffer.writef32(right,4,.5);buffer.writef32(right,8,-.75);buffer.writef32(right,12,.25)
    local l=buffer.create(20); local q=buffer.create(20)
    buffer.writef32(l,16,7); buffer.writef32(q,16,9)
    local free=w:Space(); assert(free>4 and w:Write({left,right})==4 and w:Space()==free-4,"writer accepts frames")
    buffer.writef32(left,0,.875)
    assert(r:Peek({l,q})==0,"not yet transferred")
    assert(not pcall(function() w:Write({left}) end) and not pcall(function() r:Read({l,l}) end) and not pcall(function() w:Write({left,buffer.create(8)}) end),"shape rejection")
    task.wait()
    assert(w:Space()==free and r:Peek({l,q})==4,"simulated stream transfer")
    assert(buffer.readf32(l,0)==.125 and buffer.readf32(q,0)==-.125 and buffer.readf32(l,12)==-.25 and buffer.readf32(l,16)==7 and buffer.readf32(q,16)==9,"copied payload and trailing bytes")
    local p=buffer.create(8); local s=buffer.create(8)
    assert(r:Peek({p,s})==2 and buffer.readf32(p,4)==-.5 and r:Read({p,s})==2,"peek and partial read")
    assert(r:Read({l,q})==2 and buffer.readf32(l,0)==.75 and buffer.readf32(q,4)==.25 and r:Read({p,s})==0,"consume exact frames")
    local many=buffer.create((free+10)*4); local other=buffer.create((free+10)*4)
    assert(w:Write({many,other})==free and w:Space()==0,"bounded partial writes")
    w.WindowSize=Enum.AudioWindowSize.Medium; assert(w:Space()>free,"resize resets writer")
    w.WindowSize=Enum.AudioWindowSize.Small
    assert(w:Write({left,right})==4)
    wire.TargetInstance=nil
    task.wait()
    assert(r:Read({l,q})==0,"disconnected no data")
    wire.TargetInstance=r
    r.Layout=Enum.AudioChannelLayout.Mono
    assert(w:Write({left,right})==4)
    task.wait()
    assert(r:Read({l})==0,"mismatch no transport")
    r.Layout=Enum.AudioChannelLayout.Stereo
    w:Write({left,right});task.wait()
    local copy=m:Clone();copy:SetProperty("Name","StreamCopy");copy:SetProperty("Parent",workspace)
    assert(copy.Reader.Wire.Connected and copy.Reader.Wire.SourceInstance==copy.Writer and copy.Reader:Read({l,q})==0,"clone has config, not samples")
    assert(r:Read({l,q})==4,"original samples preserved")
    local full=buffer.create(free*4);local full2=buffer.create(free*4)
    for i=0,free-1 do buffer.writeu32(full,i*4,i+100);buffer.writeu32(full2,i*4,i+200) end
    assert(w:Write({full,full2})==free);task.wait()
    local almost=buffer.create((free-3)*4);local almost2=buffer.create((free-3)*4)
    assert(r:Read({almost,almost2})==free-3,"leave 3 at ring end")
    local tail=buffer.create(8);local tail2=buffer.create(8)
    buffer.writeu32(tail,0,50001);buffer.writeu32(tail,4,50002);buffer.writeu32(tail2,0,60001);buffer.writeu32(tail2,4,60002)
    assert(w:Write({tail,tail2})==2);task.wait()
    assert(r:Read({l,q})==5 and buffer.readu32(l,0)==free+97 and buffer.readu32(l,8)==free+99 and buffer.readu32(l,12)==50001 and buffer.readu32(q,16)==60002,"wrapped ring reads exact order")
    assert(w:Write({full,full2})==free);task.wait()
    assert(w:Write({tail,tail2})==2);task.wait()
    assert(r:Read({p,s})==2 and buffer.readu32(p,0)==102 and buffer.readu32(s,4)==203,"reader overflow keeps newest")
    r.WindowSize=Enum.AudioWindowSize.Medium;r.WindowSize=Enum.AudioWindowSize.Small
    local second=Instance.new("AudioStreamWriter",m);second.Name="SecondWriter"
    local secondWire=Instance.new("Wire",r);secondWire.SourceInstance=second;secondWire.TargetInstance=r
    assert(secondWire.Connected and w:Write({left,right})==4);task.wait()
    assert(r:Read({l,q})==0,"ambiguous multi-source transport not mixed")
    print("LOCAL_AUDIO_STREAM_TRANSPORT_OK")
    """};
scene.Scripts.Add(lua);var logs=new List<string>();var runtime=new LuaXRuntime(scene,output:logs.Add);runtime.Run(lua.Id);
for(int step=0;step<16&&runtime.HasPendingScripts;step++)runtime.Update(.05f);
if(!logs.SequenceEqual(["LOCAL_AUDIO_STREAM_TRANSPORT_OK",$"{lua.Name} finished."]))throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LOCAL_AUDIO_STREAM_TRANSPORT_OK");
var restored=JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(scene,GameProjectStore.JsonOptions),GameProjectStore.JsonOptions)!;GameProjectStore.EnsureProject(restored);
restored.Scripts.Clear();var check=new GameScript {Source="""
    local m=workspace.StreamGraph
    assert(m.Writer.Layout=="Stereo" and m.Writer.WindowSize=="Small" and m.Reader.Wire.Connected and m.Reader:Read({buffer.create(16),buffer.create(16)})==0,"config reload without stream frames")
    print("LOCAL_AUDIO_STREAM_RELOAD_OK")
    """};restored.Scripts.Add(check);logs.Clear();new LuaXRuntime(restored,output:logs.Add).Run(check.Id);
if(!logs.SequenceEqual(["LOCAL_AUDIO_STREAM_RELOAD_OK",$"{check.Name} finished."]))throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LOCAL_AUDIO_STREAM_RELOAD_OK");
restored.Scripts.Clear();var exported=new GameScript {Source="""
    assert(not pcall(function() workspace.StreamGraph.Writer:Space() end),"Studio only")
    print("LOCAL_AUDIO_STREAM_STUDIO_ONLY_OK")
    """};restored.Scripts.Add(exported);logs.Clear();new LuaXRuntime(restored,output:logs.Add,isStudio:false).Run(exported.Id);
if(!logs.SequenceEqual(["LOCAL_AUDIO_STREAM_STUDIO_ONLY_OK",$"{exported.Name} finished."]))throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LOCAL_AUDIO_STREAM_STUDIO_ONLY_OK");

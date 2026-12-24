using System.Numerics;
using BullerStudio.Models;
using BullerStudio.Services;
var scene=new GameProject();
var part=new SceneNode {Type="Part",Name="SourcePart",Position=[12,3,7]};
scene.Workspace.Children.Add(part);
var source=new SceneNode {Type="Sound",Name="LocalCopySource",Asset="nonexistent-fixture.wav",Looped=true,
    Volume=.4f,PlaybackSpeed=1,Playing=false,RollOffMinDistance=4,RollOffMaxDistance=50};
var effect=new SceneNode {Type="PitchShiftSoundEffect",Name="Pitch",PitchShiftOctave=1.5f,Enabled=true};
source.Children.Add(effect);part.Children.Add(source);
var group=new SceneNode {Type="SoundGroup",Name="SnapshotGroup",SoundGroupVolume=.6f};
var groupEffect=new SceneNode {Type="EchoSoundEffect",Name="Echo",EchoDelay=.25f,Enabled=true};
group.Children.Add(groupEffect);
scene.SoundService.Children.Add(group);source.SoundGroupId=group.Id;
var client=new SceneNode {Type="Script",Name="SoundCopyClient",RunContext="Client"};
scene.Workspace.Children.Add(client);
var lua=new GameScript {Id=client.Id,Name=client.Name,Source="""
    local service=game:GetService("SoundService")
    assert(type(service.PlayLocalSound)=="function","PlayLocalSound missing")
    local sound=workspace.SourcePart.LocalCopySource
    local originalSignals=0
    sound.Played:Connect(function() originalSignals=originalSignals+1 end)
    sound.Volume=.8
    sound.TimePosition=3
    sound.PlaybackSpeed=1.5
    assert(service:PlayLocalSound(sound)==nil)
    assert(not sound.Playing and sound.Looped and sound.TimePosition==3)
    sound.Volume=.2
    sound.TimePosition=5
    sound.PlaybackSpeed=.5
    sound.Pitch.Octave=.75
    game.SoundService.SnapshotGroup.Volume=.2
    game.SoundService.SnapshotGroup.Echo.Delay=.7
    workspace.SourcePart.Position=Vector3.new(20,1,-2)
    service.PlayLocalSound(sound)
    assert(not sound.Playing and originalSignals==0)
    assert(not pcall(function() service:PlayLocalSound(workspace) end))
    assert(not pcall(function() service:PlayLocalSound({Id=sound.Id}) end))
    assert(not pcall(function() service:PlayLocalSound(sound,1) end))
    sound:Destroy()
    assert(not pcall(function() service:PlayLocalSound(sound) end))
    print("LOCAL_SOUND_COPY_READY")
    """};
scene.Scripts.Add(lua);
var logs=new List<string>();
var runtime=new LuaXRuntime(scene, output: logs.Add);
runtime.Run(lua.Id);
if (!logs.Contains("LOCAL_SOUND_COPY_READY")) throw new Exception(string.Join(Environment.NewLine,logs));
var copies=runtime.GetLocalSoundCopies();
if(copies.Count!=2) throw new Exception("Expected two independent copies.");
var first=copies[0];var second=copies[1];
static bool Near(float a,float b)=>Math.Abs(a-b)<.00001f;
if(first.Sound.Id==source.Id || second.Sound.Id==source.Id || first.Sound.Id==second.Sound.Id ||
    first.Sound.Asset!="nonexistent-fixture.wav" || !first.Sound.Playing || first.Sound.Looped ||
    second.Sound.Looped || !second.Sound.Playing || source.Playing ||
    !Near(first.Sound.Volume,.8f) || !Near(second.Sound.Volume,.2f) ||
    !Near(first.Sound.SoundTimePosition,3) || !Near(second.Sound.SoundTimePosition,5) ||
    !Near(first.Sound.PlaybackSpeed,1.5f) || !Near(second.Sound.PlaybackSpeed,.5f) ||
    first.Position!=new Vector3(12,3,7) || second.Position!=new Vector3(20,1,-2) ||
    first.Sound.RollOffMinDistance!=4 || first.Sound.RollOffMaxDistance!=50 ||
    !Near(first.Sound.Children.Single().PitchShiftOctave,1.5f) || !Near(second.Sound.Children.Single().PitchShiftOctave,.75f) ||
    first.SoundGroup is not {} firstGroup || second.SoundGroup is not {} secondGroup ||
    !Near(firstGroup.SoundGroupVolume,.6f) || !Near(secondGroup.SoundGroupVolume,.2f) ||
    !Near(firstGroup.Children.Single().EchoDelay,.25f) || !Near(secondGroup.Children.Single().EchoDelay,.7f))
    throw new Exception("Copy did not preserve actual call-time source state.");
if(GameProjectStore.Flatten(scene).Any(node=>node.Id==first.Sound.Id || node.Id==second.Sound.Id ||
    node.Id==firstGroup.Id || node.Id==secondGroup.Id))
    throw new Exception("Transient copy leaked into the DataModel.");
var gain=LocalSoundAttenuation.CalculateVolumeAtPosition(first.Sound,first.Position,[12,3,7],firstGroup.SoundGroupVolume,1);
if(Math.Abs(gain-.48)>.00001) throw new Exception("Local spatial copy gain diverged from native attenuation helper.");
runtime.FireSoundSignal(first.Sound,"Played");
runtime.SynchronizeExternalProperty(first.Sound,"Playing");
first.Sound.Playing=false;
if(runtime.GetLocalSoundCopies().Count!=1) throw new Exception("Completed host copy not pruned.");
second.Sound.Playing=false;
if(runtime.GetLocalSoundCopies().Count!=0) throw new Exception("Completed host copy remained queued.");
lua.Source="""
    local a=Instance.new("Attachment",workspace.SourcePart)
    a.Position=Vector3.new(1,2,3)
    local sound=Instance.new("Sound",a)
    sound.SoundId="nonexistent-attachment-fixture.wav"
    game.SoundService:PlayLocalSound(sound)
    print("LOCAL_SOUND_COPY_ATTACHMENT_OK")
    """;
runtime.Run(lua.Id);
var attachmentCopy=runtime.GetLocalSoundCopies().Single();
if(!logs.Contains("LOCAL_SOUND_COPY_ATTACHMENT_OK") || attachmentCopy.Position!=new Vector3(21,3,1))
    throw new Exception("Attachment world snapshot failed: "+attachmentCopy.Position+" | "+string.Join(" | ",logs));
attachmentCopy.Sound.Playing=false;
var server=new GameScript {Source="""
    local s=Instance.new("Sound")
    assert(not pcall(function() game.SoundService:PlayLocalSound(s) end))
    print("LOCAL_SOUND_COPY_SERVER_GUARD_OK")
    """};
scene.Scripts.Add(server);
runtime.Run(server.Id);
if(!logs.Contains("LOCAL_SOUND_COPY_SERVER_GUARD_OK") || runtime.GetLocalSoundCopies().Count!=0)
    throw new Exception("Server copy guard failed.");
lua.Source="""
    local effectOverflow=Instance.new("Sound")
    for i=1,33 do Instance.new("EchoSoundEffect",effectOverflow) end
    assert(not pcall(function() game.SoundService:PlayLocalSound(effectOverflow) end))
    local s=Instance.new("Sound")
    for i=1,32 do game.SoundService:PlayLocalSound(s) end
    assert(not pcall(function() game.SoundService:PlayLocalSound(s) end))
    assert(not s.Playing)
    print("LOCAL_SOUND_COPY_LIMIT_OK")
    """;
runtime.Run(lua.Id);
var bounded=runtime.GetLocalSoundCopies();
if(!logs.Contains("LOCAL_SOUND_COPY_LIMIT_OK") || bounded.Count!=32 ||
    bounded.Select(x=>x.Sound.Id).Distinct().Count()!=32 || bounded.Any(x=>x.Position!=null || x.SoundGroup!=null))
    throw new Exception("Detached/global copy queue bound failed.");
bounded[0].Sound.Playing=false;
lua.Source="game.SoundService:PlayLocalSound(Instance.new('Sound')) print('LOCAL_SOUND_COPY_RECLAIM_OK')";
runtime.Run(lua.Id);
if(!logs.Contains("LOCAL_SOUND_COPY_RECLAIM_OK") || runtime.GetLocalSoundCopies().Count!=32)
    throw new Exception("Completed slot not reclaimed.");
lua.Source="print('LOCAL_SOUND_COPY_RESET_OK')";
runtime.RunAll();
if(!logs.Contains("LOCAL_SOUND_COPY_RESET_OK") || runtime.GetLocalSoundCopies().Count!=0)
    throw new Exception("Local sound copies survived runtime reset.");
Console.WriteLine("LOCAL_SOUND_COPY_OK");

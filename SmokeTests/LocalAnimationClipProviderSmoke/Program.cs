using BullerStudio.Models;
using BullerStudio.Services;

var scene=new GameProject();
var memory=new SceneNode {Type="ModuleScript",Name="AnimationIds"};
scene.ReplicatedStorage.Children.Add(memory);
scene.Scripts.Add(new GameScript {Id=memory.Id,Name=memory.Name,Source="return {}"});
var lua=new GameScript {Source="""
    local provider=game:GetService("AnimationClipProvider")
    local legacy=game:GetService("KeyframeSequenceProvider")
    assert(provider==game.AnimationClipProvider and provider==game:FindService("AnimationClipProvider"))
    assert(legacy==game.KeyframeSequenceProvider and legacy==game:FindService("KeyframeSequenceProvider"))
    assert(provider:IsA("AnimationClipProvider") and legacy:IsA("KeyframeSequenceProvider"))
    local sequence=Instance.new("KeyframeSequence")
    sequence.Name="SnapshotClip"
    sequence.Loop=true
    sequence.Priority=Enum.AnimationPriority.Action
    local first=Instance.new("Keyframe",sequence)
    first.Name="First"
    first.Time=0
    local middle=Instance.new("Keyframe",sequence)
    middle.Name="Middle"
    middle.Time=.25
    local marker=Instance.new("KeyframeMarker",middle)
    marker.Name="Hit"
    marker.Value="local-marker"
    local last=Instance.new("Keyframe",sequence)
    last.Name="Last"
    last.Time=1
    local pose=Instance.new("Pose",last)
    pose.Name="TestPose"
    pose.Weight=.5
    pose:SetProperty("Position",Vector3.new(2,3,4))
    local id=provider:RegisterAnimationClip(sequence)
    local secondId=legacy:RegisterKeyframeSequence(sequence)
    assert(type(id)=="string" and string.find(id,"buller-animation://",1,true)==1 and id~=secondId)
    assert(not pcall(function() provider:RegisterAnimationClip(workspace) end))
    assert(not pcall(function() provider:RegisterAnimationClip(Instance.new("CurveAnimation")) end))
    local copy=legacy:GetKeyframeSequenceAsync(id)
    assert(copy~=sequence and copy.Parent==nil and copy.Name=="SnapshotClip" and copy.Loop)
    assert(copy.Priority==Enum.AnimationPriority.Action and #copy:GetKeyframes()==3)
    assert(copy.Middle and copy.Last, "named frames")
    assert(copy.Middle.Hit and copy.Last.TestPose, "named marker and pose")
    assert(copy.Middle.Hit.Value=="local-marker" and copy.Last.TestPose.Weight==.5,"marker/weight")
    assert(copy.Last.TestPose.Position~=nil,"pose position")
    assert(copy.Last.TestPose.Position==Vector3.new(2,3,4),"pose position value")
    copy.Last.Time=2
    copy:Destroy()
    last.Time=5
    marker.Value="mutated"
    sequence:Destroy()
    local snapshot=provider:GetAnimationClipAsync(id)
    assert(snapshot.Last and snapshot.Middle and snapshot.Middle.Hit,"snapshot names")
    assert(snapshot.Parent==nil and snapshot.Last.Time==1 and snapshot.Middle.Hit.Value=="local-marker","snapshot content")
    local other=provider:GetAnimationClipAsync(secondId)
    assert(other.Last,"other named frame")
    assert(other~=snapshot and other.Last.Time==1,"other content")
    assert(not pcall(function() provider:GetAnimationClipAsync("rbxassetid://12345") end))
    local attached=Instance.new("KeyframeSequence",workspace)
    attached.Name="LocalSource"
    local localFrame=Instance.new("Keyframe",attached)
    localFrame.Time=.5
    local fromName=provider:GetAnimationClipAsync("LocalSource")
    assert(fromName and #fromName:GetKeyframes()==1,"from name")
    assert(fromName~=attached and fromName:GetKeyframes()[1].Time==.5,"from name content")
    fromName:Destroy()
    attached:Destroy()
    snapshot:Destroy()
    other:Destroy()
    local model=Instance.new("Model",workspace)
    local animator=Instance.new("Animator",Instance.new("AnimationController",model))
    local animation=Instance.new("Animation",workspace)
    animation.AnimationId=id
    local track=animator:LoadAnimation(animation)
    assert(track and track.Length==1 and track.Looped and track.Priority==Enum.AnimationPriority.Action)
    local event
    track:GetMarkerReachedSignal("Hit"):Connect(function(value) event=value end)
    track:Play(0)
    task.wait(.4)
    assert(event=="local-marker" and animator:GetTrackByAnimationId(id)==track)
    track:Stop()
    require(game.ReplicatedStorage.AnimationIds).id=id
    print("LOCAL_ANIMATION_CLIP_PROVIDER_OK")
    """};
scene.Scripts.Add(lua);
var logs=new List<string>();
var runtime=new LuaXRuntime(scene, output: logs.Add);
runtime.Run(lua.Id);
for(var i=0;i<20;i++) runtime.Update(.05f);
if (!logs.SequenceEqual(["LOCAL_ANIMATION_CLIP_PROVIDER_OK",$"{lua.Name} finished."])) throw new Exception(string.Join(Environment.NewLine,logs));
lua.Source="""
    local id=require(game.ReplicatedStorage.AnimationIds).id
    assert(type(id)=="string")
    assert(not pcall(function() game.AnimationClipProvider:GetAnimationClipAsync(id) end))
    assert(not pcall(function() game.KeyframeSequenceProvider:GetKeyframeSequenceAsync(id) end))
    print("LOCAL_ANIMATION_REGISTRY_RESET_OK")
    """;
logs.Clear();
runtime.RunAll();
if (!logs.SequenceEqual(["LOCAL_ANIMATION_REGISTRY_RESET_OK"])) throw new Exception(string.Join(Environment.NewLine,logs));
Console.WriteLine("LOCAL_ANIMATION_CLIP_PROVIDER_OK");
Console.WriteLine("LOCAL_ANIMATION_REGISTRY_RESET_OK");

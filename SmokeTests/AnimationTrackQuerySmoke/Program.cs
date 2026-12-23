using BullerStudio.Models;
using BullerStudio.Services;

var project = new GameProject();
var input = new GameScript { Source = """
    local clip = Instance.new("KeyframeSequence", workspace)
    clip.Name = "WalkClip"
    clip.Loop = true
    local first = Instance.new("Keyframe", clip)
    local last = Instance.new("Keyframe", clip)
    last.Time = 1
    local model = Instance.new("Model", workspace)
    local controller = Instance.new("AnimationController", model)
    local animator = Instance.new("Animator", controller)
    local animation = Instance.new("Animation", workspace)
    animation.AnimationId = "WalkClip"
    local track = animator:LoadAnimation(animation)
    assert(#animator:GetPlayingAnimationTracks() == 0)
    assert(animator:GetTrackByAnimationId("WalkClip") == nil)
    track:Play()
    assert(animator:GetTrackByAnimationId("WalkClip") == track)
    assert(controller:GetPlayingAnimationTracks()[1] == track)
    assert(animator:GetTrackByAnimationId("Missing") == nil)
    track:AdjustSpeed(0)
    assert(animator:GetTrackByAnimationId("WalkClip") == track)
    local otherModel = Instance.new("Model", workspace)
    local humanoid = Instance.new("Humanoid", otherModel)
    local secondTrack = humanoid:LoadAnimation(animation)
    secondTrack:Play()
    assert(humanoid:GetPlayingAnimationTracks()[1] == secondTrack)
    assert(humanoid.Animator:GetTrackByAnimationId("WalkClip") == secondTrack)
    assert(animator:GetTrackByAnimationId("WalkClip") == track)
    track:Stop()
    assert(animator:GetTrackByAnimationId("WalkClip") == nil)
    assert(#controller:GetPlayingAnimationTracks() == 0)
    assert(humanoid:GetPlayingAnimationTracks()[1] == secondTrack)
    print("ANIMATION_TRACK_QUERY_RUNTIME_OK")
    """ };
project.Scripts.Add(input);
var logs = new List<string>();
new LuaXRuntime(project, output: logs.Add).Run(input.Id);
if (!logs.Contains("ANIMATION_TRACK_QUERY_RUNTIME_OK")) throw new Exception(string.Join(Environment.NewLine, logs));

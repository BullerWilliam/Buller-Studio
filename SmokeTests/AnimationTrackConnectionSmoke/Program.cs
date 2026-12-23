using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var lua = new GameScript
{
    Source = """
        local clip = Instance.new("KeyframeSequence", workspace)
        clip.Name = "ConnectionClip"
        clip.Loop = false
        local first = Instance.new("Keyframe", clip)
        local last = Instance.new("Keyframe", clip)
        last.Time = .125
        local model = Instance.new("Model", workspace)
        local controller = Instance.new("AnimationController", model)
        local animator = Instance.new("Animator", controller)
        local animation = Instance.new("Animation", workspace)
        animation.AnimationId = "ConnectionClip"
        local track = animator:LoadAnimation(animation)
        local staleStopped, staleEnded
        local stopped = track.Stopped:Connect(function(...)
            assert(select("#", ...) == 0)
            staleStopped:Disconnect()
            print("STOPPED")
        end)
        staleStopped = track.Stopped:Connect(function() print("STALE_STOP") end)
        local ended = track.Ended:Connect(function(...)
            assert(select("#", ...) == 0)
            staleEnded:Disconnect()
            print("ENDED")
        end)
        staleEnded = track.Ended:Connect(function() print("STALE_END") end)
        assert(typeof(track.Stopped) == "RBXScriptSignal")
        assert(typeof(track.Ended) == "RBXScriptSignal")
        assert(typeof(stopped) == "RBXScriptConnection" and stopped.Connected)
        assert(typeof(ended) == "RBXScriptConnection" and ended.Connected)
        track:Play()
        track:Stop()
        assert(not staleStopped.Connected)
        staleStopped:Disconnect()
        track:Play()
        print("READY")
        """
};
scene.Scripts.Add(lua);
var logs = new List<string>();
var runtime = new LuaXRuntime(scene, output: logs.Add);
runtime.Run(lua.Id);
runtime.UpdateBeforePhysics(.125f);
var actual = logs.Where(line => line == "STOPPED" || line == "ENDED" || line == "READY" || line.StartsWith("STALE_", StringComparison.Ordinal)).ToArray();
if (!actual.SequenceEqual(["STOPPED", "READY", "STOPPED", "ENDED"]) ||
    logs.Any(line => line.Contains("error", StringComparison.OrdinalIgnoreCase)))
    throw new Exception(string.Join(Environment.NewLine, logs));
Console.WriteLine("AnimationTrack stopped and ended connection lifecycle passed.");

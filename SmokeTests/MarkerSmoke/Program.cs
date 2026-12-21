using System.IO;
using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var project = new GameProject();
var lua = new GameScript
{
    Source = """
        local clip = Instance.new("KeyframeSequence", workspace)
        clip.Name = "MarkerClip"
        clip.Loop = true
        local first = Instance.new("Keyframe", clip)
        local middle = Instance.new("Keyframe", clip)
        local last = Instance.new("Keyframe", clip)
        middle.Time = 0.125
        last.Time = 0.25
        local function marker(frame, value)
            local point = Instance.new("KeyframeMarker")
            point.Name = "Step"
            point.Value = value
            frame:AddMarker(point)
            return point
        end
        marker(first, "start")
        marker(middle, "left")
        marker(middle, "right")
        marker(last, "end")
        local removed = marker(middle, "removed")
        middle:RemoveMarker(removed)
        assert(#middle:GetMarkers() == 2 and middle:GetMarkers()[2].Value == "right")
        local model = Instance.new("Model", workspace)
        local controller = Instance.new("AnimationController", model)
        local animator = Instance.new("Animator", controller)
        local animation = Instance.new("Animation", workspace)
        animation.AnimationId = "MarkerClip"
        local track = animator:LoadAnimation(animation)
        local signal = track:GetMarkerReachedSignal("Step")
        local connection = signal:Connect(function(value) print("marker", value) end)
        local ignored = signal:Connect(function() print("IGNORED_MARKER") end)
        ignored:Disconnect()
        assert(connection.Connected and not ignored.Connected)
        track:Play()
        """
};
project.Scripts.Add(lua);
var logs = new List<string>();
var runtime = new LuaXRuntime(project, output: logs.Add);
runtime.Run(lua.Id);
runtime.UpdateBeforePhysics(.125f);
runtime.UpdateBeforePhysics(.125f);
runtime.UpdateBeforePhysics(.125f);
var actual = logs.Where(line => line.StartsWith("marker\t", StringComparison.Ordinal)).ToArray();
string[] expected = ["marker\tstart", "marker\tleft", "marker\tright", "marker\tend", "marker\tstart", "marker\tleft", "marker\tright"];
if (!actual.SequenceEqual(expected) || logs.Any(line => line.Contains("IGNORED_MARKER", StringComparison.Ordinal)))
    throw new Exception(string.Join(Environment.NewLine, logs));
var json = JsonSerializer.Serialize(project, GameProjectStore.JsonOptions);
var restored = JsonSerializer.Deserialize<GameProject>(json, GameProjectStore.JsonOptions)!;
GameProjectStore.EnsureProject(restored);
var payloads = GameProjectStore.Flatten(restored.Workspace.Children).Where(node => node.Type == "KeyframeMarker")
    .Select(node => node.KeyframeMarkerValue).ToArray();
if (!payloads.SequenceEqual(new string?[] { "start", "left", "right", "end" }))
    throw new Exception("KeyframeMarker payloads did not survive the save round trip.");
CheckImportedMarkers();
Console.WriteLine("KeyframeMarker passed.");

static void CheckImportedMarkers()
{
    var temp = Directory.CreateTempSubdirectory("buller-marker-smoke-");
    try
    {
        var project = new GameProject { ProjectPath = temp.FullName };
        Directory.CreateDirectory(Path.Combine(temp.FullName, "assets"));
        var relative = Path.Combine("assets", "markers.json");
        File.WriteAllText(Path.Combine(temp.FullName, relative), """
            {
              "length": 0.25,
              "keyframes": [
                {"time":0, "poses":{}},
                {"time":0.125, "poses":{}, "markers":[{"name":"Hit","value":"imported"},{"name":"Hit"}]},
                {"time":0.25, "poses":{}, "markers":[{"name":"Hit","value":"end"}]}
              ]
            }
            """);
        project.Assets.Add(new ProjectAsset { Name = "MarkerAsset", RelativePath = relative });
        var lua = new GameScript
        {
            Source = """
                local model = Instance.new("Model", workspace)
                local controller = Instance.new("AnimationController", model)
                local animator = Instance.new("Animator", controller)
                local animation = Instance.new("Animation", workspace)
                animation.AnimationId = "MarkerAsset"
                local track = animator:LoadAnimation(animation)
                assert(track and track.Length == 0.25)
                track:GetMarkerReachedSignal("Hit"):Connect(function(value) print("imported-marker", "[" .. value .. "]") end)
                local ended = 0
                track.Ended:Connect(function()
                    ended = ended + 1
                    print("imported-ended")
                    if ended == 1 then track:Play() end
                end)
                track:Play()
                """
        };
        project.Scripts.Add(lua);
        var logs = new List<string>();
        var runtime = new LuaXRuntime(project, output: logs.Add);
        runtime.Run(lua.Id);
        runtime.UpdateBeforePhysics(.125f);
        runtime.UpdateBeforePhysics(.125f);
        runtime.UpdateBeforePhysics(.125f);
        runtime.UpdateBeforePhysics(.125f);
        var actual = logs.Where(line => line.StartsWith("imported-", StringComparison.Ordinal)).ToArray();
        string[] cycle = ["imported-marker\t[imported]", "imported-marker\t[]", "imported-marker\t[end]", "imported-ended"];
        var expected = cycle.Concat(cycle);
        if (!actual.SequenceEqual(expected))
            throw new Exception(string.Join(Environment.NewLine, logs));
    }
    finally
    {
        temp.Delete(true);
    }
}

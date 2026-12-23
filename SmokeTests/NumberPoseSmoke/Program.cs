using BullerStudio.Models;
using BullerStudio.Services;
using System.Text.Json;

var scene = new GameProject();
var driver = new GameScript { Source = """
    local sequence = Instance.new("KeyframeSequence", workspace)
    local frame = Instance.new("Keyframe", sequence)
    local pose = Instance.new("NumberPose")
    assert(pose and pose:IsA("PoseBase") and not pose:IsA("ValueBase"))
    frame:AddPose(pose)
    pose:SetProperty("Name", "ScalarPose")
    assert(pose.Parent == frame and frame:GetPoses()[1] == pose)
    local changes = 0
    pose:GetPropertyChangedSignal("Value"):Connect(function() changes = changes+1 end)
    pose.Value = 0.125
    assert(pose.Value == 0.125 and pose:GetProperty("Value") == 0.125 and changes == 1)
    pose.Value = 0.125
    pose.Value = "bad"
    assert(changes == 1 and pose.Value == 0.125)
    pose:SetProperty("Value", 0.75)
    pose.Weight = 0.5
    pose.EasingStyle = "Linear"
    pose.EasingDirection = "Out"
    assert(pose.Value == 0.75 and changes == 2 and pose.Weight == 0.5 and pose.EasingDirection == "Out")
    assert(pose:Clone().Value == 0.75)
    print("NUMBER_POSE_OK")
    """ };
scene.Scripts.Add(driver);
var logs = new List<string>();
var runtime = new LuaXRuntime(scene, output: logs.Add);
runtime.Run(driver.Id);
if (!logs.Contains("NUMBER_POSE_OK")) throw new Exception(string.Join("\n",logs));
var restored = JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(scene,GameProjectStore.JsonOptions),GameProjectStore.JsonOptions)!;
GameProjectStore.EnsureProject(restored);
var n = GameProjectStore.Flatten(restored).Single(n => n.Name == "ScalarPose");
if (n.NumberValue != 0.75 || n.PoseWeight != 0.5f || n.PoseEasingDirection != "Out") throw new Exception("NumberPose persistence failed.");
Console.WriteLine("NumberPose data authoring passed.");

using BullerStudio.Models;
using BullerStudio.Services;

var project = new GameProject();
var input = new GameScript { Source = """
    local sequence = Instance.new("KeyframeSequence", workspace)
    local frame = Instance.new("Keyframe", sequence)
    frame:SetProperty("Name", "RemoveKeyframe")
    local otherSequence = Instance.new("KeyframeSequence", workspace)
    local otherFrame = Instance.new("Keyframe", otherSequence)
    sequence:RemoveKeyframe(otherFrame)
    assert(otherFrame.Parent == otherSequence)
    assert(sequence:FindFirstChild("RemoveKeyframe") == frame)
    sequence:RemoveKeyframe(frame)
    assert(frame.Parent == nil and #sequence:GetKeyframes() == 0)
    sequence:AddKeyframe(frame)
    assert(frame.Parent == sequence and #sequence:GetKeyframes() == 1)
    local pose = Instance.new("Pose", frame)
    pose:SetProperty("Name", "RemovePose")
    local marker = Instance.new("KeyframeMarker", frame)
    local number = Instance.new("NumberPose", frame)
    frame:RemovePose(marker)
    assert(marker.Parent == frame)
    assert(frame:FindFirstChild("RemovePose") == pose)
    local snapshot = frame:GetPoses()
    frame:RemovePose(number)
    frame:RemovePose(pose)
    assert(number.Parent == nil and pose.Parent == nil and #snapshot == 2 and #frame:GetPoses() == 0)
    frame:AddPose(pose)
    frame:AddPose(number)
    assert(#frame:GetPoses() == 2)
    local sub = Instance.new("Pose", pose)
    sub:SetProperty("Name", "RemoveSubPose")
    pose:RemoveSubPose(sub)
    assert(sub.Parent == nil and #pose:GetSubPoses() == 0)
    pose:AddSubPose(sub)
    assert(sub.Parent == pose)
    frame:RemoveMarker(marker)
    assert(marker.Parent == nil and #frame:GetMarkers() == 0)
    frame:AddMarker(marker)
    assert(marker.Parent == frame)
    print("ANIMATION_HIERARCHY_RUNTIME_OK")
    """ };
project.Scripts.Add(input);
var logs = new List<string>();
new LuaXRuntime(project, output: logs.Add).Run(input.Id);
if (!logs.Contains("ANIMATION_HIERARCHY_RUNTIME_OK")) throw new Exception(string.Join(Environment.NewLine, logs));

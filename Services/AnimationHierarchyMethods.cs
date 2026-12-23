using BullerStudio.Models;

namespace BullerStudio.Services;

internal static class AnimationHierarchyMethods
{
    internal static bool CanRemove(SceneNode parent, SceneNode child, string type) =>
        (child.Type == type || type == "Pose" && child.Type == "NumberPose") && parent.Children.Contains(child);

    internal static bool IsReserved(SceneNode node, string name) =>
        node.Type == "KeyframeSequence" && name is ("GetKeyframes" or "AddKeyframe" or "RemoveKeyframe")
        || node.Type == "Keyframe" && name is ("GetPoses" or "AddPose" or "RemovePose" or "GetMarkers" or "AddMarker" or "RemoveMarker")
        || node.Type == "Pose" && name is ("GetSubPoses" or "AddSubPose" or "RemoveSubPose");
}

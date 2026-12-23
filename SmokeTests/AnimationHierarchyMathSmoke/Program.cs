using BullerStudio.Models;
using BullerStudio.Services;

var sequence = new SceneNode { Type = "KeyframeSequence" };
var frame = new SceneNode { Type = "Keyframe" };
var other = new SceneNode { Type = "Keyframe" };
var pose = new SceneNode { Type = "Pose" };
var number = new SceneNode { Type = "NumberPose" };
var marker = new SceneNode { Type = "KeyframeMarker" };
sequence.Children.Add(frame);
frame.Children.AddRange([pose, number, marker]);
bool Allow(SceneNode p, SceneNode c, string t) => AnimationHierarchyMethods.CanRemove(p, c, t);
if (!Allow(sequence, frame, "Keyframe") || Allow(sequence, other, "Keyframe")
    || !Allow(frame, pose, "Pose") || !Allow(frame, number, "Pose")
    || Allow(frame, marker, "Pose") || !Allow(frame, marker, "KeyframeMarker")
    || Allow(sequence, pose, "Pose")) throw new Exception("Invalid removal selection");
foreach (var name in new[] {"GetKeyframes","AddKeyframe","RemoveKeyframe"})
    if (!AnimationHierarchyMethods.IsReserved(sequence, name)) throw new Exception(name);
foreach (var name in new[] {"GetPoses","AddPose","RemovePose","GetMarkers","AddMarker","RemoveMarker"})
    if (!AnimationHierarchyMethods.IsReserved(frame, name)) throw new Exception(name);
foreach (var name in new[] {"GetSubPoses","AddSubPose","RemoveSubPose"})
    if (!AnimationHierarchyMethods.IsReserved(pose, name)) throw new Exception(name);
if (AnimationHierarchyMethods.IsReserved(other, "RemoveSubPose")) throw new Exception("Wrong class");
Console.WriteLine("ANIMATION_HIERARCHY_OK");

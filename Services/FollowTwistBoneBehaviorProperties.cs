using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private static bool IsFollowTwistBoneBehaviorProperty(SceneNode node, string name) =>
        node.Type == "FollowTwistBoneBehavior" && name.ToLowerInvariant() is "axis" or "axismode" or "counterrotate" or "driver" or "endbone" or "startbone" or "weight";

    private static FollowTwistBoneBehaviorData GetFollowTwistData(SceneNode node) => node.FollowTwistBoneBehavior ?? new FollowTwistBoneBehaviorData();

    private DynValue GetFollowTwistBoneBehaviorProperty(SceneNode node, string name)
    {
        var data = GetFollowTwistData(node);
        return name.ToLowerInvariant() switch
        {
            "axis" => DynValue.NewString(data.Axis), "axismode" => DynValue.NewString(data.AxisMode),
            "counterrotate" => DynValue.NewBoolean(data.CounterRotate), "driver" => GetObjectValueReference(data.DriverId),
            "endbone" => GetObjectValueReference(data.EndBoneId), "startbone" => GetObjectValueReference(data.StartBoneId),
            "weight" => DynValue.NewNumber(data.Weight), _ => DynValue.Nil
        };
    }

    private DynValue SetFollowTwistBoneBehaviorProperty(SceneNode node, string name, DynValue value)
    {
        if (!instances.TryGetValue(node.Id, out var instance) || !IsLiveInstance(node, instance)) throw new ScriptRuntimeException("FollowTwistBoneBehavior is not live.");
        var data = node.FollowTwistBoneBehavior ?? new FollowTwistBoneBehaviorData(); var key = name.ToLowerInvariant(); var canonical = key switch { "axis" => "Axis", "axismode" => "AxisMode", "counterrotate" => "CounterRotate", "driver" => "Driver", "endbone" => "EndBone", "startbone" => "StartBone", _ => "Weight" };
        switch (key)
        {
            case "axis" when value.Type == DataType.String && value.String is "X" or "Y" or "Z": if (data.Axis == value.String) return DynValue.Nil; data.Axis = value.String; break;
            case "axismode" when value.Type == DataType.String && value.String is "Local" or "Follower" or "StartToEndBone": if (data.AxisMode == value.String) return DynValue.Nil; data.AxisMode = value.String; break;
            case "counterrotate" when value.Type == DataType.Boolean: if (data.CounterRotate == value.Boolean) return DynValue.Nil; data.CounterRotate = value.Boolean; break;
            case "weight" when value.Type == DataType.Number && double.IsFinite(value.Number) && value.Number >= 0 && value.Number <= 1: if (data.Weight == (float)value.Number) return DynValue.Nil; data.Weight = (float)value.Number; break;
            case "driver" or "endbone" or "startbone":
                if (value.IsNil()) { if (key == "driver") { if (data.DriverId.Length == 0) return DynValue.Nil; data.DriverId = string.Empty; } else if (key == "endbone") { if (data.EndBoneId.Length == 0) return DynValue.Nil; data.EndBoneId = string.Empty; } else { if (data.StartBoneId.Length == 0) return DynValue.Nil; data.StartBoneId = string.Empty; } break; }
                // The pinned dump declares these three members as Instance,
                // not Bone. Keep the local authoring layer type-accurate; no
                // twist solver is run to impose a narrower target contract.
                var target = ReadLiveInstance(value); if (target is null) throw new ScriptRuntimeException($"{canonical} must reference a live Instance or nil.");
                if (key == "driver") { if (data.DriverId == target.Id) return DynValue.Nil; data.DriverId = target.Id; } else if (key == "endbone") { if (data.EndBoneId == target.Id) return DynValue.Nil; data.EndBoneId = target.Id; } else { if (data.StartBoneId == target.Id) return DynValue.Nil; data.StartBoneId = target.Id; } break;
            default: throw new ScriptRuntimeException($"Invalid FollowTwistBoneBehavior.{canonical} value.");
        }
        node.FollowTwistBoneBehavior = data; NotifyPropertyChanged(node, canonical, GetFollowTwistBoneBehaviorProperty(node, canonical)); return DynValue.Nil;
    }

    private void ClearFollowTwistBoneBehaviorReferences(IReadOnlySet<string> removedIds)
    {
        foreach (var node in KnownNodes().Where(item => item.Type == "FollowTwistBoneBehavior" && item.FollowTwistBoneBehavior is not null).ToArray())
        {
            if (!instances.TryGetValue(node.Id, out var instance) || !IsLiveInstance(node, instance)) continue;
            var data = node.FollowTwistBoneBehavior!;
            foreach (var (id, name, setter) in new[] { (data.DriverId, "Driver", (Action)(() => data.DriverId = string.Empty)), (data.StartBoneId, "StartBone", (Action)(() => data.StartBoneId = string.Empty)), (data.EndBoneId, "EndBone", (Action)(() => data.EndBoneId = string.Empty)) })
                if (removedIds.Contains(id)) { setter(); NotifyPropertyChanged(node, name, DynValue.Nil); }
        }
    }
}

using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private static bool IsPoseTransformMember(SceneNode node, string name) =>
        node.Type == "Pose" && name.ToLowerInvariant() is "cframe" or "position" or "rotation";

    private DynValue GetPoseTransformProperty(SceneNode node, string name) =>
        name.ToLowerInvariant() switch
        {
            "position" => VectorValue(node.Position),
            "rotation" => VectorValue(node.Rotation),
            "cframe" => InstancePivotMath.TryFrame(node.Position, node.Rotation, out var frame) ? MakeCFrame(frame) : DynValue.Nil,
            _ => DynValue.Nil
        };

    private DynValue SetPoseTransformProperty(SceneNode node, string name, DynValue value)
    {
        if (!instances.TryGetValue(node.Id, out var instance) || !IsLiveInstance(node, instance))
            throw new ScriptRuntimeException("The Pose is no longer live.");
        var position = node.Position;
        var rotation = node.Rotation;
        if (name.Equals("CFrame", StringComparison.OrdinalIgnoreCase))
        {
            if (!IsTypedValue(value, "CFrame") || !cframeComponents.TryGetValue(value.Table, out var target)
                || !CFrameDirection.IsRigid(target) || target.Take(3).Any(v => Math.Abs(v) > 1000000))
                throw new ScriptRuntimeException("Pose.CFrame must be a rigid CFrame within the local position bounds.");
            if (InstancePivotMath.TryFrame(position, rotation, out var current)
                && current.Take(3).SequenceEqual(target.Take(3))
                && current.Skip(3).Zip(target.Skip(3)).All(pair => Math.Abs(pair.First-pair.Second) <= .000001f))
                return DynValue.Nil;
            position = target[..3];
            rotation = PivotToMath.Degrees(target);
        }
        else
        {
            if (!TryReadVector3(value, out var vector))
                throw new ScriptRuntimeException($"Pose.{name} must be a finite Vector3.");
            if (name.Equals("Position", StringComparison.OrdinalIgnoreCase))
                position = LimitVector(VectorArray(vector), -1000000, 1000000);
            else
                rotation = LimitVector(VectorArray(vector), -360000, 360000);
        }
        var positionChanged = !node.Position.SequenceEqual(position);
        var rotationChanged = !node.Rotation.SequenceEqual(rotation);
        if (!positionChanged && !rotationChanged) return DynValue.Nil;
        node.Position = position;
        node.Rotation = rotation;
        if (positionChanged) NotifyPropertyChanged(node, "Position", VectorValue(position));
        if (rotationChanged) NotifyPropertyChanged(node, "Rotation", VectorValue(rotation));
        NotifyPropertyChanged(node, "CFrame", GetPoseTransformProperty(node, "CFrame"));
        return DynValue.Nil;
    }
}

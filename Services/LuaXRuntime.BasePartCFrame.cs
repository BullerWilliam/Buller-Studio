using BullerStudio.Models;
using System.Runtime.CompilerServices;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private sealed class ModelPositionPublication(float[] position)
    {
        internal float[] Position = position;
    }

    private readonly ConditionalWeakTable<Table, ModelPositionPublication> publishedModelPositions = new();

    private void PublishPosition(SceneNode node, Table instance, DynValue value)
    {
        instance.Set("Position", value);
        if (SceneNodeTypes.IsModel(node))
        {
            var position = ReadVector(value, SceneModelService.GetPivot(node));
            publishedModelPositions.GetValue(instance, _ => new ModelPositionPublication(position)).Position = position;
        }
    }

    private bool HasPendingModelPosition(SceneNode node, Table instance)
    {
        var previous = publishedModelPositions.TryGetValue(instance, out var publication) ? publication.Position : SceneModelService.GetPivot(node);
        return instance.Get("Position").Type == DataType.Table &&
            !ReadVector(instance.Get("Position"), previous).SequenceEqual(previous);
    }

    private void RefreshBasePartModelAncestors(SceneNode node)
    {
        for (var ancestor = FindParentNode(node); ancestor is not null; ancestor = FindParentNode(ancestor))
        {
            if (!SceneNodeTypes.IsModel(ancestor) || !instances.TryGetValue(ancestor.Id, out var instance)) continue;
            if (!HasPendingModelPosition(ancestor, instance)) PublishPosition(ancestor, instance, VectorValue(SceneModelService.GetPivot(ancestor)));
            if (ancestor.PrimaryPart == node.Id && ReadVector(instance.Get("Rotation"), ancestor.Rotation).SequenceEqual(ancestor.Rotation))
            {
                if(node.BasePartPivotOffset is not null&&SceneModelService.TryGetPartPivotFrame(node,out var pivot))
                {ancestor.Position=pivot[..3];ancestor.Rotation=PivotToMath.Degrees(pivot);}
                else {ancestor.Position=[..node.Position];ancestor.Rotation=[..node.Rotation];}
                instance.Set("Rotation", VectorValue(ancestor.Rotation));
            }
        }
    }

    private static bool IsBasePartCFrameMember(SceneNode node, string property) =>
        SceneNodeTypes.IsBasePart(node) && property.Equals("CFrame", StringComparison.OrdinalIgnoreCase);

    private DynValue GetBasePartCFrame(SceneNode node) =>
        TryReadLiveAttachmentFrame(node, out var frame) ? MakeCFrame(frame) : DynValue.Nil;

    private DynValue SetBasePartCFrame(SceneNode node, DynValue value)
    {
        if (!IsTypedValue(value, "CFrame") || !cframeComponents.TryGetValue(value.Table, out var target)
            || !instances.TryGetValue(node.Id, out var instance) || !IsLiveInstance(node, instance)
            || !CFrameOrthonormalization.TryNormalize(target, out var normalized)
            || normalized.Take(3).Any(component => Math.Abs(component) > 1000000)) return DynValue.Nil;
        float[] position = normalized[..3];
        float[] rotation = PivotToMath.Degrees(normalized);
        var pendingRotation = TryReadVector3(instance.Get("Rotation"), out var requested) ? VectorArray(requested) : node.Rotation;
        if (InstancePivotMath.TryFrame(position, pendingRotation, out var pendingFrame)
            && Enumerable.Range(3, 9).All(i => Math.Abs((double)pendingFrame[i] - normalized[i]) <= 1e-6))
            rotation = [.. pendingRotation];
        if (!InstancePivotMath.TryFrame(position, rotation, out var recomposed) || !CFrameDirection.IsRigid(recomposed)
            || Enumerable.Range(3, 9).Any(i => Math.Abs((double)recomposed[i] - normalized[i]) > 2e-5)) return DynValue.Nil;
        bool positionChanged = !node.Position.SequenceEqual(position);
        bool rotationChanged = !node.Rotation.SequenceEqual(rotation);
        node.Position = position;
        node.Rotation = rotation;
        instance.Set("Position", VectorValue(position));
        instance.Set("Rotation", VectorValue(rotation));
        RefreshBasePartModelAncestors(node);
        if (!positionChanged && !rotationChanged) return DynValue.Nil;
        MarkScriptDrivenTransform(node);
        if (positionChanged) NotifyPropertyChanged(node, "Position", VectorValue(position));
        if (rotationChanged) NotifyPropertyChanged(node, "Rotation", VectorValue(rotation));
        NotifyPropertyChanged(node, "CFrame", GetBasePartCFrame(node));
        return DynValue.Nil;
    }
}

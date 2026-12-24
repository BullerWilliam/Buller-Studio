using BullerStudio.Models;
using System.Numerics;

namespace BullerStudio.Services;

public static class SceneModelService
{
    public static bool ContainsPrimaryPart(SceneNode model, string partId) => SceneNodeTypes.IsModel(model)
        && GameProjectStore.Flatten(model.Children).Any(node => node.Id == partId && SceneNodeTypes.IsBasePart(node));

    public static bool SetPrimaryPart(SceneNode model, SceneNode? part)
    {
        if (!SceneNodeTypes.IsModel(model) || part is not null && (!SceneNodeTypes.IsBasePart(part) || !ContainsPrimaryPart(model, part.Id))) return false;
        model.PrimaryPart = part?.Id ?? string.Empty;
        model.HasModelPivot = part is not null;
        if (part is not null)
        {
            if(part.BasePartPivotOffset is not null&&TryGetPartPivotFrame(part,out var pivot))
            {
                model.Position=pivot[..3];model.Rotation=PivotToMath.Degrees(pivot);
            }
            else {model.Position=[..part.Position];model.Rotation=[..part.Rotation];}
        }
        return true;
    }

    public static float[] GetPivot(SceneNode model)
    {
        if (SceneNodeTypes.IsModel(model) && !string.IsNullOrEmpty(model.PrimaryPart)
            && GameProjectStore.Flatten(model.Children).FirstOrDefault(node => node.Id == model.PrimaryPart && SceneNodeTypes.IsBasePart(node)) is { } primaryPart)
            return primaryPart.BasePartPivotOffset is not null&&TryGetPartPivotFrame(primaryPart,out var primaryPivot)?primaryPivot[..3]:(float[])primaryPart.Position.Clone();
        if (model.HasModelPivot) return (float[])model.Position.Clone();
        var parts = GameProjectStore.Flatten(model.Children)
            .Where(node => SceneNodeTypes.IsBasePart(node) || node.Type == "ImageLabel")
            .ToArray();
        if (parts.Length == 0) return (float[])model.Position.Clone();

        var lower = new[] { float.PositiveInfinity, float.PositiveInfinity, float.PositiveInfinity };
        var upper = new[] { float.NegativeInfinity, float.NegativeInfinity, float.NegativeInfinity };
        foreach (var part in parts)
        {
            var rotation = RotationMath.FromDegrees(part.Rotation);
            var localAxes = new[]
            {
                Vector3.TransformNormal(Vector3.UnitX, rotation),
                Vector3.TransformNormal(Vector3.UnitY, rotation),
                Vector3.TransformNormal(Vector3.UnitZ, rotation)
            };
            for (var axis = 0; axis < 3; axis++)
            {
                var halfExtent = Enumerable.Range(0, 3).Sum(localAxis => Math.Abs(axis switch
                {
                    0 => localAxes[localAxis].X,
                    1 => localAxes[localAxis].Y,
                    _ => localAxes[localAxis].Z
                }) * Math.Abs(part.Size[localAxis]) * .5f);
                lower[axis] = Math.Min(lower[axis], part.Position[axis] - halfExtent);
                upper[axis] = Math.Max(upper[axis], part.Position[axis] + halfExtent);
            }
        }
        return [
            (lower[0] + upper[0]) * .5f,
            (lower[1] + upper[1]) * .5f,
            (lower[2] + upper[2]) * .5f
        ];
    }

    public static bool TrySetWorldPivot(SceneNode model, float[] target)
    {
        if (!SceneNodeTypes.IsModel(model) || ContainsPrimaryPart(model, model.PrimaryPart) ||
            !CFrameDirection.IsRigid(target) || target.Take(3).Any(value => Math.Abs(value) > 1000000)) return false;
        var position = target[..3];
        var rotation = PivotToMath.Degrees(target);
        if (!rotation.All(float.IsFinite)) return false;
        if (model.HasModelPivot && model.Position.SequenceEqual(position) && model.Rotation.SequenceEqual(rotation)) return false;
        model.Position = position;
        model.Rotation = rotation;
        model.HasModelPivot = true;
        return true;
    }

    public static float[] PartPivotOffset(SceneNode part)=>part.BasePartPivotOffset??SceneNode.IdentityCFrame();

    public static bool TryGetPartPivotFrame(SceneNode part,out float[] frame)
    {
        if(part.BasePartPivotOffset is null)return InstancePivotMath.TryFrame(part.Position,part.Rotation,out frame);
        frame=[];
        return InstancePivotMath.TryFrame(part.Position,part.Rotation,out var body)&&CFrameDirection.TryCompose(body,part.BasePartPivotOffset,false,out frame);
    }

    public static bool TryGetPivotFrame(SceneNode node, out float[] frame)
    {
        frame = [];
        if (SceneNodeTypes.IsBasePart(node))
            return TryGetPartPivotFrame(node,out frame);
        if (!SceneNodeTypes.IsModel(node)) return false;
        var primary = GameProjectStore.Flatten(node.Children)
            .FirstOrDefault(part => part.Id == node.PrimaryPart && SceneNodeTypes.IsBasePart(part));
        if (primary is not null)
            return TryGetPartPivotFrame(primary,out frame);
        if (node.HasModelPivot)
            return InstancePivotMath.TryFrame(node.Position, node.Rotation, out frame);
        return TryGetBoundingBox(node, out frame, out _);
    }

    public static bool TryGetBoundingBox(SceneNode model, out float[] frame, out float[] size)
    {
        frame = [];
        size = [];
        if (!SceneNodeTypes.IsModel(model)) return false;
        var parts = GameProjectStore.Flatten(model.Children).Where(SceneNodeTypes.IsBasePart).ToArray();
        if (model.Position is not { Length: 3 } || model.Rotation is not { Length: 3 } ||
            parts.Any(part => part.Position is not { Length: 3 } || part.Rotation is not { Length: 3 } || part.Size is not { Length: 3 })) return false;
        var primary = parts.FirstOrDefault(part => part.Id == model.PrimaryPart);
        var orientation = RotationMath.FromDegrees(primary?.Rotation ?? (model.HasModelPivot ? model.Rotation : [0, 0, 0]));
        if(primary?.BasePartPivotOffset is not null&&TryGetPartPivotFrame(primary,out var primaryFrame))orientation=RotationMath.FromDegrees(PivotToMath.Degrees(primaryFrame));
        var origin = parts.Length == 0 ? model.Position : parts[0].Position;
        return ModelBoundsMath.TryGetBounds(
            parts.Select(part => (new Vector3(part.Position[0], part.Position[1], part.Position[2]),
                new Vector3(part.Size[0], part.Size[1], part.Size[2]), RotationMath.FromDegrees(part.Rotation))),
            new Vector3(origin[0], origin[1], origin[2]), orientation, out frame, out size);
    }

    public static float[] GetExtentsSize(SceneNode model)
    {
        var parts = GameProjectStore.Flatten(model.Children)
            .Where(node => SceneNodeTypes.IsBasePart(node) || node.Type == "ImageLabel")
            .ToArray();
        if (parts.Length == 0) return [0, 0, 0];
        var lower = new[] { float.PositiveInfinity, float.PositiveInfinity, float.PositiveInfinity };
        var upper = new[] { float.NegativeInfinity, float.NegativeInfinity, float.NegativeInfinity };
        foreach (var part in parts)
        {
            var rotation = RotationMath.FromDegrees(part.Rotation);
            var axes = new[]
            {
                Vector3.TransformNormal(Vector3.UnitX, rotation),
                Vector3.TransformNormal(Vector3.UnitY, rotation),
                Vector3.TransformNormal(Vector3.UnitZ, rotation)
            };
            for (var axis = 0; axis < 3; axis++)
            {
                var extent = Enumerable.Range(0, 3).Sum(localAxis => Math.Abs(axis switch
                {
                    0 => axes[localAxis].X,
                    1 => axes[localAxis].Y,
                    _ => axes[localAxis].Z
                }) * Math.Abs(part.Size[localAxis]) * .5f);
                lower[axis] = Math.Min(lower[axis], part.Position[axis] - extent);
                upper[axis] = Math.Max(upper[axis], part.Position[axis] + extent);
            }
        }
        return [upper[0] - lower[0], upper[1] - lower[1], upper[2] - lower[2]];
    }

    public static bool MoveTo(SceneNode model, float[] position)
    {
        if (!SceneNodeTypes.IsModel(model) || position.Length != 3 || position.Any(value => !float.IsFinite(value))) return false;
        var current = GetPivot(model);
        var delta = new[] { position[0] - current[0], position[1] - current[1], position[2] - current[2] };
        if (delta.All(value => Math.Abs(value) < .000001f)) return false;
        foreach (var node in GameProjectStore.Flatten(model.Children))
        {
            if (SceneNodeTypes.IsModel(node) || SceneNodeTypes.IsBasePart(node) || node.Type == "ImageLabel")
                for (var axis = 0; axis < 3; axis++) node.Position[axis] += delta[axis];
        }
        model.Position = (float[])position.Clone();
        model.HasModelPivot = true;
        return true;
    }

    public static bool RotateTo(SceneNode model, float[] rotation)
    {
        if (!SceneNodeTypes.IsModel(model) || rotation.Length != 3 || rotation.Any(value => !float.IsFinite(value))) return false;
        if (model.Rotation.SequenceEqual(rotation)) return false;
        var pivot = GetPivot(model);
        var oldMatrix = RotationMath.FromDegrees(model.Rotation);
        var delta = Matrix4x4.Transpose(oldMatrix) * RotationMath.FromDegrees(rotation);
        var pivotVector = new Vector3(pivot[0], pivot[1], pivot[2]);
        foreach (var node in GameProjectStore.Flatten(model.Children))
        {
            if (!SceneNodeTypes.IsModel(node) && !SceneNodeTypes.IsBasePart(node) && node.Type != "ImageLabel") continue;
            var current = new Vector3(node.Position[0], node.Position[1], node.Position[2]);
            var next = pivotVector + Vector3.TransformNormal(current - pivotVector, delta);
            node.Position = [next.X, next.Y, next.Z];
            node.Rotation = RotationMath.ToDegrees(RotationMath.FromDegrees(node.Rotation) * delta);
        }
        model.Position = pivot;
        model.HasModelPivot = true;
        model.Rotation = (float[])rotation.Clone();
        return true;
    }

    public static bool ScaleTo(SceneNode model, float scale)
    {
        if (!SceneNodeTypes.IsModel(model) || !float.IsFinite(scale)) return false;
        scale = Math.Clamp(scale, .01f, 1000);
        var currentScale = float.IsFinite(model.ModelScale) && model.ModelScale > 0 ? model.ModelScale : 1;
        if (Math.Abs(scale - currentScale) < .000001f) return false;
        var factor = scale / currentScale;
        if(GameProjectStore.Flatten(model.Children).Any(node=>SceneNodeTypes.IsBasePart(node)&&node.BasePartPivotOffset is {} offset&&
            (!CFrameDirection.IsRigid(offset)||offset.Take(3).Any(v=>Math.Abs((double)v*factor)>1000000))))return false;
        var pivot = new Vector3(GetPivot(model)[0], GetPivot(model)[1], GetPivot(model)[2]);
        foreach (var node in GameProjectStore.Flatten(model.Children))
        {
            if (SceneNodeTypes.IsModel(node))
            {
                node.Position = ScalePosition(node.Position, pivot, factor);
                node.ModelScale = Math.Clamp((float.IsFinite(node.ModelScale) && node.ModelScale > 0 ? node.ModelScale : 1) * factor, .01f, 1000);
            }
            else if (SceneNodeTypes.IsBasePart(node) || node.Type == "ImageLabel")
            {
                node.Position = ScalePosition(node.Position, pivot, factor);
                node.Size = node.Size.Select(value => Math.Clamp(value * factor, .05f, 100000)).ToArray();
                if(SceneNodeTypes.IsBasePart(node)&&node.BasePartPivotOffset is {} offset)
                {var scaled=(float[])offset.Clone();for(int axis=0;axis<3;axis++)scaled[axis]*=factor;node.BasePartPivotOffset=scaled;}
            }
            else if (node.Type == "Attachment")
                node.Position = ScaleVector(node.Position, factor);
            else if (node.Type is "Weld" or "Motor" or "Motor6D")
            {
                node.Part0OffsetPosition = ScaleVector(node.Part0OffsetPosition, factor);
                node.Part1OffsetPosition = ScaleVector(node.Part1OffsetPosition, factor);
                if (node.Type == "Motor6D") node.MotorTransformPosition = ScaleVector(node.MotorTransformPosition, factor);
            }
        }
        model.Position = [pivot.X, pivot.Y, pivot.Z];
        model.HasModelPivot = true;
        model.ModelScale = scale;
        return true;
    }

    private static float[] ScalePosition(float[] position, Vector3 pivot, float factor) =>
    [
        pivot.X + (position[0] - pivot.X) * factor,
        pivot.Y + (position[1] - pivot.Y) * factor,
        pivot.Z + (position[2] - pivot.Z) * factor
    ];

    private static float[] ScaleVector(float[] vector, float factor) =>
        vector.Select(value => Math.Clamp(value * factor, -100000, 100000)).ToArray();
}

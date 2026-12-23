using BullerStudio.Models;
using System.Numerics;

namespace BullerStudio.Services;

internal sealed class EditorRotateGesture
{
    private sealed record Entry(SceneNode Node, float[] Position, float[] Rotation, bool HasPivot, float[] EffectivePosition, float[] EffectiveRotation, bool RootModel);
    private readonly Entry[] entries;
    private readonly Vector3 pivot;

    public EditorRotateGesture(IEnumerable<SceneNode> roots, float[] pivot, Func<SceneNode, float[]> getModelPivot)
    {
        this.pivot = Vector(pivot);
        var rootArray = roots.ToArray();
        static IEnumerable<SceneNode> Tree(SceneNode node) => new[] { node }.Concat(node.Children.SelectMany(Tree));
        var nested = rootArray.SelectMany(node => node.Children.SelectMany(Tree)).Select(node => node.Id).ToHashSet(StringComparer.Ordinal);
        entries = rootArray.SelectMany(Tree)
            .Where(node => node.Type == "Model" || SceneNodeTypes.IsBasePart(node) || node.Type == "ImageLabel")
            .DistinctBy(node => node.Id, StringComparer.Ordinal)
            .Select(node =>
            {
                var rootModel = node.Type == "Model" && !nested.Contains(node.Id);
                var effectiveRotation = node.Rotation;
                if (rootModel)
                {
                    var primary = Tree(node).FirstOrDefault(candidate => SceneNodeTypes.IsBasePart(candidate) && candidate.Id == node.PrimaryPart);
                    effectiveRotation = primary?.Rotation ?? (node.HasModelPivot ? node.Rotation : [0, 0, 0]);
                }
                return new Entry(node, (float[])node.Position.Clone(), (float[])node.Rotation.Clone(), node.HasModelPivot,
                    rootModel ? (float[])getModelPivot(node).Clone() : (float[])node.Position.Clone(), (float[])effectiveRotation.Clone(), rootModel);
            }).ToArray();
    }

    public bool Apply(float[] degrees)
    {
        if (degrees.Length != 3 || degrees.Any(value => !float.IsFinite(value))) return false;
        var neutral = degrees.All(value => value == 0);
        var delta = RotationMath.FromDegrees(degrees);
        var changed = false;
        foreach (var entry in entries)
        {
            var position = neutral ? (float[])entry.Position.Clone() : Array(pivot + Vector3.TransformNormal(Vector(entry.EffectivePosition) - pivot, delta));
            var rotation = neutral ? (float[])entry.Rotation.Clone() : RotationMath.ToDegrees(RotationMath.FromDegrees(entry.EffectiveRotation) * delta);
            var hasPivot = neutral ? entry.HasPivot : entry.RootModel || entry.HasPivot;
            if (!entry.Node.Position.SequenceEqual(position)) { entry.Node.Position = position; changed = true; }
            if (!entry.Node.Rotation.SequenceEqual(rotation)) { entry.Node.Rotation = rotation; changed = true; }
            if (entry.Node.HasModelPivot != hasPivot) { entry.Node.HasModelPivot = hasPivot; changed = true; }
        }
        return changed;
    }

    private static Vector3 Vector(float[] values) => new(values[0], values[1], values[2]);
    private static float[] Array(Vector3 vector) => [vector.X, vector.Y, vector.Z];
}

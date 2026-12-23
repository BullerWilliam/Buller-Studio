using BullerStudio.Models;

namespace BullerStudio.Services;

public sealed class EditorScaleGesture
{
    private sealed record Entry(SceneNode Node, float[] Position, float[] Size, float Scale);
    private readonly Entry[] entries;
    private readonly float[] pivot;

    public float Basis { get; }

    public EditorScaleGesture(IEnumerable<SceneNode> roots, float[] pivot)
    {
        this.pivot = (float[])pivot.Clone();
        static IEnumerable<SceneNode> Tree(SceneNode node) =>
            new[] { node }.Concat(node.Children.SelectMany(Tree));
        entries = roots.SelectMany(Tree)
            .Where(node => node.Type == "Model" || SceneNodeTypes.IsBasePart(node) || node.Type == "ImageLabel" || SceneNodeTypes.IsAttachment(node))
            .DistinctBy(node => node.Id, StringComparer.Ordinal)
            .Select(node => new Entry(node, (float[])node.Position.Clone(), (float[])node.Size.Clone(), node.ModelScale))
            .ToArray();
        Basis = Math.Max(.05f, entries.Where(entry => SceneNodeTypes.IsBasePart(entry.Node) || entry.Node.Type == "ImageLabel")
            .SelectMany(entry => Enumerable.Range(0, 3).Select(axis => Math.Abs(entry.Position[axis] - pivot[axis]) + Math.Abs(entry.Size[axis]) * .5f))
            .DefaultIfEmpty(1).Max());
    }

    public bool Apply(float factor)
    {
        if (!float.IsFinite(factor) || factor <= 0) return false;
        var changed = false;
        foreach (var entry in entries)
        {
            var node = entry.Node;
            var position = factor == 1 ? (float[])entry.Position.Clone() :
                SceneNodeTypes.IsAttachment(node)
                    ? entry.Position.Select(value => value * factor).ToArray()
                    : Enumerable.Range(0, 3).Select(axis => pivot[axis] + (entry.Position[axis] - pivot[axis]) * factor).ToArray();
            if (!node.Position.SequenceEqual(position))
            {
                node.Position = position;
                changed = true;
            }
            if (node.Type == "Model")
            {
                var scale = factor == 1 ? entry.Scale : Math.Clamp((float.IsFinite(entry.Scale) && entry.Scale > 0 ? entry.Scale : 1) * factor, .01f, 1000);
                if (!node.ModelScale.Equals(scale))
                {
                    node.ModelScale = scale;
                    changed = true;
                }
            }
            else if (SceneNodeTypes.IsBasePart(node) || node.Type == "ImageLabel")
            {
                var size = factor == 1 ? (float[])entry.Size.Clone() : entry.Size.Select(value => Math.Clamp(value * factor, .05f, 100000)).ToArray();
                if (!node.Size.SequenceEqual(size))
                {
                    node.Size = size;
                    changed = true;
                }
            }
        }
        return changed;
    }
}

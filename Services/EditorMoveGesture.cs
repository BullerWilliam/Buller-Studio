using BullerStudio.Models;

namespace BullerStudio.Services;

internal sealed class EditorMoveGesture
{
    private sealed record Entry(SceneNode Node, float[] Position);
    private readonly Entry[] entries;

    public EditorMoveGesture(IEnumerable<SceneNode> roots)
    {
        static IEnumerable<SceneNode> Tree(SceneNode node) => new[] { node }.Concat(node.Children.SelectMany(Tree));
        entries = roots.SelectMany(root => root.Type == "Model" ? Tree(root) : new[] { root })
            .Where(node => node.Type == "Model" || SceneNodeTypes.IsBasePart(node) || node.Type == "ImageLabel")
            .DistinctBy(node => node.Id, StringComparer.Ordinal)
            .Select(node => new Entry(node, (float[])node.Position.Clone())).ToArray();
    }

    public bool Apply(float[] delta)
    {
        if (delta.Length != 3 || delta.Any(value => !float.IsFinite(value))) return false;
        var neutral = delta.All(value => value == 0);
        var positions = entries.Select(entry => neutral ? (float[])entry.Position.Clone() :
            entry.Position.Zip(delta, (value, offset) => value + offset).ToArray()).ToArray();
        if (positions.Any(position => position.Any(value => !float.IsFinite(value)))) return false;
        var changed = false;
        for (var index = 0; index < entries.Length; index++)
        {
            var node = entries[index].Node;
            if (node.Position.SequenceEqual(positions[index])) continue;
            node.Position = positions[index];
            changed = true;
        }
        return changed;
    }
}

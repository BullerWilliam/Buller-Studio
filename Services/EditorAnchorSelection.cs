using BullerStudio.Models;

namespace BullerStudio.Services;

public static class EditorAnchorSelection
{
    public static SceneNode[] CollectParts(IEnumerable<SceneNode> selection)
    {
        IEnumerable<SceneNode> Descendants(SceneNode node) =>
            node.Children.SelectMany(child => new[] { child }.Concat(Descendants(child)));

        return selection.SelectMany(node => node.Type == "Model" ? Descendants(node) : [node])
            .Where(SceneNodeTypes.IsBasePart).DistinctBy(node => node.Id, StringComparer.Ordinal).ToArray();
    }

    public static bool? Toggle(IEnumerable<SceneNode> selection)
    {
        var parts = CollectParts(selection);
        if (parts.Length == 0) return null;
        var anchor = !parts.All(part => part.Anchored);
        foreach (var part in parts) part.Anchored = anchor;
        return anchor;
    }
}

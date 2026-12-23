using BullerStudio.Models;

namespace BullerStudio.Services;

internal static class ModelTranslation
{
    internal static bool TryTranslate(SceneNode model, float[] pivot, float[] delta)
    {
        if (model.Type != "Model" || !Valid(pivot) || !Valid(delta) || delta.All(value => value == 0)) return false;
        var updates = new List<(SceneNode Node, float[] Position)>();
        if (!Add(model, pivot)) return false;
        foreach (var child in Descendants(model))
            if ((child.Type == "Model" || SceneNodeTypes.IsBasePart(child)) && !Add(child, child.Position)) return false;
        if (updates.All(update => update.Node.Position.SequenceEqual(update.Position))) return false;
        foreach (var update in updates) update.Node.Position = update.Position;
        if (!model.HasModelPivot && !Descendants(model).Any(child => child.Id == model.PrimaryPart && SceneNodeTypes.IsBasePart(child))) model.Rotation = [0, 0, 0];
        model.HasModelPivot = true;
        return true;

        bool Add(SceneNode node, float[] position)
        {
            if (!Valid(position)) return false;
            var translated = position.Zip(delta, (value, offset) => value + offset).ToArray();
            if (!Valid(translated) || translated.Any(value => Math.Abs(value) > 1000000)) return false;
            updates.Add((node, translated));
            return true;
        }
    }

    private static bool Valid(float[] vector) => vector is { Length: 3 } && vector.All(float.IsFinite);

    private static IEnumerable<SceneNode> Descendants(SceneNode node)
    {
        foreach (var child in node.Children)
        {
            yield return child;
            foreach (var descendant in Descendants(child)) yield return descendant;
        }
    }
}

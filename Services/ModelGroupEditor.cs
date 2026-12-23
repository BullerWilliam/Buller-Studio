using BullerStudio.Models;

namespace BullerStudio.Services;

internal static class ModelGroupEditor
{
    internal static bool TryGroup(SceneNode parent, IReadOnlyList<SceneNode> sources, SceneNode model,
        Func<SceneNode, SceneNode, bool> canParent)
    {
        if (model.Type != "Model" || model.Children.Count != 0 || sources.Count == 0
            || sources.Distinct().Count() != sources.Count || parent.Children.Contains(model)
            || sources.Any(source => !parent.Children.Contains(source)) || !canParent(model, parent))
            return false;
        var siblings = parent.Children.ToArray();
        var ordered = sources.OrderBy(parent.Children.IndexOf).ToArray();
        var index = parent.Children.IndexOf(ordered[0]);
        var committed = false;
        try
        {
            parent.Children.Insert(index, model);
            foreach (var source in ordered)
            {
                if (!canParent(source, model)) return false;
                parent.Children.Remove(source);
                model.Children.Add(source);
            }
            if (!canParent(model, parent)) return false;
            committed = true;
            return true;
        }
        finally
        {
            if (!committed)
            {
                parent.Children.Clear();
                parent.Children.AddRange(siblings);
                model.Children.Clear();
            }
        }
    }
}

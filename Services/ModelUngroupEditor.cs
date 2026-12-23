using BullerStudio.Models;

namespace BullerStudio.Services;

internal static class ModelUngroupEditor
{
    internal static bool TryUngroup(SceneNode model, SceneNode parent,
        Func<SceneNode, SceneNode, bool> canParent, Func<IEnumerable<SceneNode>> remainingNodes,
        out SceneNode[] children)
    {
        children = [];
        var index = parent.Children.IndexOf(model);
        if (model.Type != "Model" || index < 0 || ReferenceEquals(model, parent)) return false;

        var siblings = parent.Children.ToArray();
        var originalChildren = model.Children.ToArray();
        var committed = false;
        try
        {
            foreach (var child in originalChildren)
            {
                if (!canParent(child, parent)) return false;
                model.Children.Remove(child);
                parent.Children.Insert(index++, child);
            }
            parent.Children.Remove(model);
            committed = true;
        }
        finally
        {
            if (!committed)
            {
                parent.Children.Clear();
                parent.Children.AddRange(siblings);
                model.Children.Clear();
                model.Children.AddRange(originalChildren);
            }
        }

        foreach (var node in remainingNodes())
        {
            if (node.Type == "ObjectValue" && node.ObjectValueId == model.Id) node.ObjectValueId = string.Empty;
            if (node.Type is ("SelectionBox" or "SelectionSphere" or "Highlight" or "BillboardGui" or "SurfaceGui") && node.Adornee == model.Id)
                node.Adornee = string.Empty;
            if (node.Type == "Player" && node.Character == model.Id) node.Character = string.Empty;
        }
        children = originalChildren;
        return true;
    }
}

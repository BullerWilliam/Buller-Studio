using BullerStudio.Models;

namespace BullerStudio.Services;

public static class ExplorerSelectionPath
{
    public static IReadOnlyList<SceneNode> Find(IEnumerable<SceneNode> roots, string id)
    {
        var path = new List<SceneNode>();
        bool Search(IEnumerable<SceneNode> nodes)
        {
            foreach (var node in nodes)
            {
                if (!node.IsExplorerVisible) continue;
                path.Add(node);
                if (string.Equals(node.Id, id, StringComparison.Ordinal) || Search(node.Children)) return true;
                path.RemoveAt(path.Count - 1);
            }
            return false;
        }
        Search(roots);
        return path;
    }
}

using BullerStudio.Models;

namespace BullerStudio.Services;

internal static class InstanceAncestry
{
    internal static bool IsBelow(SceneNode descendant, SceneNode ancestor, Func<SceneNode, SceneNode?> parent)
    {
        for (var item = parent(descendant); item is not null; item = parent(item))
            if (ReferenceEquals(item, ancestor)) return true;
        return false;
    }

    internal static string FullName(SceneNode node, Func<SceneNode, SceneNode?> parent, Func<SceneNode, string> name)
    {
        var names = new Stack<string>();
        for (SceneNode? item = node; item is not null; item = parent(item)) names.Push(name(item));
        return string.Join('.', names);
    }
}

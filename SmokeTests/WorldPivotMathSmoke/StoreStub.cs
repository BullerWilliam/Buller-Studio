using BullerStudio.Models;
namespace BullerStudio.Services;
internal static class GameProjectStore
{
    internal static IEnumerable<SceneNode> Flatten(IEnumerable<SceneNode> nodes)
    {
        foreach(var node in nodes)
        {
            yield return node;
            foreach(var descendant in Flatten(node.Children))yield return descendant;
        }
    }
}

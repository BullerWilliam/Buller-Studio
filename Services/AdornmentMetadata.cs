using BullerStudio.Models;

namespace BullerStudio.Services;

internal static class AdornmentMetadata
{
    internal static bool IsRoot(SceneNode node) => node.Type is "SelectionBox" or "SelectionSphere" or "ForceField" || LocalHandleAdornmentData.IsLocalAdornment(node);
    internal static bool IsFolderTree(SceneNode node) => node.Type == "Folder" && node.Children.All(IsFolderTree);
    internal static bool IsInside(SceneNode destination, IEnumerable<SceneNode> nodes) =>
        nodes.Any(node => IsRoot(node) && Contains(node, destination));
    private static bool Contains(SceneNode root, SceneNode target) =>
        ReferenceEquals(root, target) || root.Children.Any(child => Contains(child, target));
}

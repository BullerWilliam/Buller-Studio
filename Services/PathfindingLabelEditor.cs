using BullerStudio.Models;

namespace BullerStudio.Services;

internal static class PathfindingLabelEditor
{
    internal static bool TryApply(SceneNode node, string label, Action recordEdit)
    {
        switch (node.Type)
        {
            case "PathfindingModifier":
                if (node.PathfindingModifierLabel == label) return true;
                node.PathfindingModifierLabel = label;
                break;
            case "PathfindingLink":
                if (node.PathfindingLinkLabel == label) return true;
                node.PathfindingLinkLabel = label;
                break;
            default:
                return false;
        }
        recordEdit();
        return true;
    }
}

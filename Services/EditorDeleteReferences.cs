using BullerStudio.Models;

namespace BullerStudio.Services;

public static class EditorDeleteReferences
{
    public static void Clear(IEnumerable<SceneNode> nodes, IReadOnlySet<string> removedIds)
    {
        foreach (var node in nodes)
        {
            if (node.Type == "Camera" && removedIds.Contains(node.Subject))
            {
                node.Subject = string.Empty;
                if (node.CameraMode == "Subject") node.CameraMode = "Custom";
            }
            if (node.Type == "Player" && removedIds.Contains(node.Character))
                node.Character = string.Empty;
            if (node.Type is ("Seat" or "VehicleSeat") && removedIds.Contains(node.Occupant))
                node.Occupant = string.Empty;
        }
    }
}

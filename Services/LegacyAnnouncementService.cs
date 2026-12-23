using BullerStudio.Models;

namespace BullerStudio.Services;

public static class LegacyAnnouncementService
{
    public static bool IsAnnouncement(SceneNode? node) => node?.Type is "Message" or "Hint";

    public static bool CanParent(SceneNode source, string? parentType) => IsAnnouncement(source) && source.Children.Count == 0
        && parentType is ("Workspace" or "PlayerGui" or "StarterGui" or "ReplicatedStorage" or "ReplicatedFirst" or "ServerStorage" or "ServerScriptService" or "Folder" or "Configuration" or "Model");

    public static (string Message, string Hint) GetPresentation(SceneNode workspace, SceneNode? playerGui)
    {
        var visible = (playerGui?.Children ?? []).Concat(workspace.Children).ToArray();
        string Text(string type) => visible.FirstOrDefault(node => node.Type == type && !string.IsNullOrEmpty(node.LegacyAnnouncementText))?.LegacyAnnouncementText ?? string.Empty;
        return (Text("Message"), Text("Hint"));
    }
}

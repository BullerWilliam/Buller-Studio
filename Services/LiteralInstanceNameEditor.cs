using BullerStudio.Models;

namespace BullerStudio.Services;

internal static class LiteralInstanceNameEditor
{
    internal static bool IsEditable(SceneNode node) => node.Type is not ("Workspace" or "Players" or "Teams" or "Lighting" or "SoundService" or "ReplicatedStorage" or "ReplicatedFirst" or "ServerScriptService" or "ServerStorage" or "StarterPack" or "StarterPlayer" or "Terrain" or "Gui" or "StarterGui" or "LocalizationService" or "MaterialService" or "TextChatService");

    internal static bool TryApply(GameProject project, SceneNode node, string name, out bool changed, out GameScript? script)
    {
        changed = false;
        script = null;
        if (!IsEditable(node) || string.IsNullOrWhiteSpace(name)) return false;
        if (node.Type is "Script" or "LocalScript" or "ModuleScript") script = project.Scripts.FirstOrDefault(item => item.Id == node.Id);
        if (node.Name == name && (script is null || script.Name == name)) return true;
        node.Name = name;
        if (script is not null) script.Name = name;
        changed = true;
        return true;
    }
}

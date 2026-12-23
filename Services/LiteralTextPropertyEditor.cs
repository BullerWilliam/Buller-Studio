using BullerStudio.Models;

namespace BullerStudio.Services;

internal static class LiteralTextPropertyEditor
{
    internal static bool TryApply(SceneNode node, string property, string text, out bool changed)
    {
        changed = false;
        switch (node.Type, property)
        {
            case ("TextLabel" or "TextButton" or "TextBox", "Text"):
                if (node.Text == text) return true;
                node.Text = text;
                break;
            case ("TextBox", "PlaceholderText"):
                if (node.PlaceholderText == text) return true;
                node.PlaceholderText = text;
                break;
            case ("ProximityPrompt", "ActionText"):
                if (node.ActionText == text) return true;
                node.ActionText = text;
                break;
            case ("ProximityPrompt", "ObjectText"):
                if (node.ObjectText == text) return true;
                node.ObjectText = text;
                break;
            default:
                return false;
        }
        changed = true;
        return true;
    }
}

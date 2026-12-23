using BullerStudio.Models;

namespace BullerStudio.Services;

internal static class ScriptEditorDraft
{
    internal static bool Apply(IEnumerable<GameScript> scripts, string id, string text)
    {
        var current = scripts.FirstOrDefault(script => script.Id == id);
        if (current is null || current.Source == text) return false;
        current.Source = text;
        return true;
    }
}

using System.Text.Json;
using BullerStudio.Models;

namespace BullerStudio.Services;

internal static class AssetHistoryBarrier
{
    internal static string PreserveImports(Stack<string> undo, Stack<string> redo, IReadOnlyList<ProjectAsset> imported,
        string committedSnapshot, JsonSerializerOptions options)
    {
        string AddImports(string snapshot)
        {
            var project = JsonSerializer.Deserialize<GameProject>(snapshot, options) ?? throw new JsonException("Invalid project history.");
            foreach (var asset in imported)
                if (!project.Assets.Any(item => item.Id == asset.Id)) project.Assets.Add(asset);
            return JsonSerializer.Serialize(project, options);
        }
        var updatedUndo = undo.Reverse().Select(AddImports).ToArray();
        var updatedRedo = redo.Reverse().Select(AddImports).ToArray();
        undo.Clear(); redo.Clear();
        foreach (var snapshot in updatedUndo) undo.Push(snapshot);
        foreach (var snapshot in updatedRedo) redo.Push(snapshot);
        return committedSnapshot;
    }

    internal static string Rebase(Stack<string> undo, Stack<string> redo, string committedSnapshot)
    {
        undo.Clear();
        redo.Clear();
        return committedSnapshot;
    }
}

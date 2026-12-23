using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

void Check(bool valid, string message)
{
    if (!valid) throw new Exception(message);
}
if (args.Length == 1)
{
    var source = File.ReadAllText(args[0]);
    Check(source.Contains("var preserved = imported.Count == 0 || PreserveImportedAssetHistory(imported);") &&
        source.Contains("if (asset.RelativePath == previousPath) return;\n            RebaseAssetHistory();"),
        "Asset import/move leaves stale project undo snapshots");
}
var options = new JsonSerializerOptions();
var added = new ProjectAsset { Name = "new.png", RelativePath = "assets/new.png" };
var first = JsonSerializer.Serialize(new GameProject { Name = "first" }, options);
var second = JsonSerializer.Serialize(new GameProject { Name = "second" }, options);
var importUndo = new Stack<string>([first, second]);
var importRedo = new Stack<string>([second, first]);
Check(AssetHistoryBarrier.PreserveImports(importUndo, importRedo, [added], "committed", options) == "committed", "Import current snapshot lost");
var undoProjects = importUndo.Select(value => JsonSerializer.Deserialize<GameProject>(value, options)!).ToArray();
var redoProjects = importRedo.Select(value => JsonSerializer.Deserialize<GameProject>(value, options)!).ToArray();
Check(undoProjects.Select(item => item.Name).SequenceEqual(["second", "first"]) && redoProjects.Select(item => item.Name).SequenceEqual(["first", "second"]), "History order or prior edit lost");
Check(undoProjects.Concat(redoProjects).All(item => item.Assets.Single().Id == added.Id), "Imported assets lost across undo/redo");
var undo = new Stack<string>(["old asset path", "old scene"]);
var redo = new Stack<string>(["old redo"]);
var current = AssetHistoryBarrier.Rebase(undo, redo, "new asset path");
Check(undo.Count == 0 && redo.Count == 0 && current == "new asset path", "History not rebased after committed filesystem change");
undo.Push(current);
current = "new asset path with changed scene";
Check(undo.Pop() == "new asset path", "Following edits must use committed asset paths");
Console.WriteLine("Asset history barrier passed.");

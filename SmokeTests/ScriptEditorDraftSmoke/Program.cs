using BullerStudio.Models;
using BullerStudio.Services;
using System.Text.Json;

void Check(bool valid, string message)
{
    if (!valid) throw new Exception(message);
}
var source = File.ReadAllText(args.Length == 1 ? args[0] : Path.Combine(AppContext.BaseDirectory, "../../../../../MainWindow.xaml.cs"));
Check(source.Contains("document.Closing += (_, _) => CommitScriptDocument(scriptId);"), "Closing an inactive script document does not commit its own draft");
Check(source.Contains("document.Closed += (_, _) =>") && source.Contains("scriptEditors.Remove(scriptId);"), "Closed script editor not removed from cache");
Check(source.Contains("if (isRestoring || project is null || !scriptEditors.TryGetValue(scriptId, out var editor)) return;"), "Snapshot restore can commit stale draft");
Check(source.Contains("ReferenceEquals(item.Content, DockManager.ActiveContent)"), "Active content payload is not resolved to its document");
var project = new GameProject();
var initial = new GameScript { Source = "old" };
project.Scripts.Add(initial);
var restored = JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(project))!;
Check(ScriptEditorDraft.Apply(restored.Scripts, initial.Id, "new\n"), "Draft not committed");
Check(restored.Scripts[0].Source == "new\n" && initial.Source == "old", "Commit did not update current project only");
Check(!ScriptEditorDraft.Apply(restored.Scripts, initial.Id, "new\n"), "No-op incorrectly marked changed");
restored.Scripts.Clear();
Check(!ScriptEditorDraft.Apply(restored.Scripts, initial.Id, "stale"), "Deleted script was committed");
Console.WriteLine("Script draft commit passed.");

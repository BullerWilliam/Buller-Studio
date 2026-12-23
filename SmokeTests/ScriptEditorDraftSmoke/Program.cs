using BullerStudio.Models;
using BullerStudio.Services;
using System.Text.Json;

void Check(bool valid, string message)
{
    if (!valid) throw new Exception(message);
}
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

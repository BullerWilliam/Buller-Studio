var source = File.ReadAllText(args.Length == 1 ? args[0] : Path.Combine(AppContext.BaseDirectory, "../../../../../MainWindow.xaml.cs"));
void Require(bool condition, string message) { if (!condition) throw new Exception(message); }
string Body(string method, string next)
{
    var start = source.IndexOf(method, StringComparison.Ordinal);
    return source[start..source.IndexOf(next, start, StringComparison.Ordinal)];
}
var insert = Body("private async Task AddNodeToParentAsync", "private void ExplorerAddObject_Click");
Require(insert.Contains("ReferenceEquals(FindSceneNode(parent.Id), parent)"), "Stale insert menu can write to a detached parent");
Require(insert.IndexOf("CommitScriptEditor();", StringComparison.Ordinal) >= 0 && insert.IndexOf("CommitScriptEditor();", StringComparison.Ordinal) < insert.IndexOf("if (type is", StringComparison.Ordinal), "Insertion autosave loses active draft");
Require(insert.Split("await SaveProjectAsync();").Length == 3 && !insert.Contains("await GameProjectStore.SaveAsync"), "Uncaught insertion autosave can crash the editor");
var save = Body("private async Task SaveProjectAsync()", "private void RefreshEditor()");
Require(save.Contains("catch (Exception exception) { ShowError(exception); }"), "Failed autosave lacks error handling");
var terrain = Body("private async Task ApplyTerrainEditAsync", "private void InsertModel_Click");
Require(terrain.IndexOf("CommitScriptEditor();", StringComparison.Ordinal) >= 0 && terrain.IndexOf("CommitScriptEditor();", StringComparison.Ordinal) < terrain.IndexOf("var changed = edit();", StringComparison.Ordinal), "Terrain autosave loses active draft");
Console.WriteLine("Insert autosave safety wiring passed.");

var source = File.ReadAllText(args.Length == 1 ? args[0] : Path.Combine(AppContext.BaseDirectory, "../../../../../MainWindow.xaml.cs"));
var start = source.IndexOf("private async Task BuildAsync()", StringComparison.Ordinal);
var end = source.IndexOf("private void Included_Click", start, StringComparison.Ordinal);
var build = source[start..end];
void Require(bool condition, string message)
{
    if (!condition) throw new Exception(message);
}
Require(build.Contains("if (project is null || pendingProjectOperations != 0 || projectExitSave.InProgress) return;"), "Build can overlap project operations");
Require(build.IndexOf("pendingProjectOperations++;", StringComparison.Ordinal) < build.IndexOf("await buildService.BuildAsync", StringComparison.Ordinal), "Build must mark pending before await");
Require(build.IndexOf("IsEnabled = false;", StringComparison.Ordinal) >= 0 && build.IndexOf("IsEnabled = false;", StringComparison.Ordinal) < build.IndexOf("await buildService.BuildAsync", StringComparison.Ordinal), "Editor is not frozen during export");
Require(build.IndexOf("StopSceneTransform();", StringComparison.Ordinal) < build.IndexOf("CommitScriptEditor();", StringComparison.Ordinal) && build.Contains("StopSceneTransform();"), "Pending scene transform not committed");
Require(build.Contains("finally { IsEnabled = true; pendingProjectOperations--; }"), "Build must release editor on success/failure");
foreach (var method in new[] {"SaveProjectAsync()", "AddNodeToParentAsync(SceneNode parent, string type, string name)", "ApplyTerrainEditAsync(string title, Func<IReadOnlyList<SceneNode>> edit)"})
    Require(source.Contains("private async Task " + method + "\n    {\n        if (project is null || pendingProjectOperations != 0 || projectExitSave.InProgress) return;"), "Concurrent entry bypasses guard: " + method);
Console.WriteLine("Editor build operation guard wiring passed.");

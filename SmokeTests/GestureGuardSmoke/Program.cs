var source = File.ReadAllText(args.Length == 1 ? args[0] : Path.Combine(AppContext.BaseDirectory, "../../../../../MainWindow.xaml.cs"));
void Require(bool condition, string message) { if (!condition) throw new Exception(message); }
string Body(string method, string next)
{
    var start = source.IndexOf(method, StringComparison.Ordinal);
    return source[start..source.IndexOf(next, start, StringComparison.Ordinal)];
}
Require(source.Contains("SceneViewport.LostMouseCapture +=") && source.Contains("GuiPreviewCanvas.LostMouseCapture +="), "Capture loss bypasses gesture finalization");
Require(source.Contains("Deactivated += (_, _) => { StopCameraMovement(); StopGuiTransform(); StopSceneTransform();"), "Deactivation leaves unfinished transform");
Require(source.Contains("if (!SceneViewport.CaptureMouse()) StopSceneTransform();"), "Failed scene capture leaves drag active");
Require(source.Contains("if (!GuiPreviewCanvas.CaptureMouse()) StopGuiTransform();"), "Failed GUI capture leaves drag active");
foreach (var (method, next) in new[] { ("private async Task SaveProjectAsync()", "private void RefreshEditor()"), ("private async Task SaveAndExitAsync", "private void FileMenu_Click"), ("private void UndoEdit()", "private void RedoEdit()"), ("private void RedoEdit()", "private void RestoreSnapshot(") })
{
    var body = Body(method, next);
    Require(body.Contains("StopSceneTransform();") && body.IndexOf("StopSceneTransform();", StringComparison.Ordinal) < body.IndexOf("CommitScriptEditor();", StringComparison.Ordinal), "Gesture missed before " + method);
}
Require(Body("private void SceneViewport_PreviewMouseRightButtonDown", "private void SceneViewport_PreviewMouseRightButtonUp").Contains("StopSceneTransform();"), "Camera can start during scene drag");
Require(Body("private void StopCameraMovement()", "private static (float Yaw").Contains("if (wasDragging && !isTransformDragging && Mouse.Captured == SceneViewport) Mouse.Capture(null);"), "Camera stop can release scene gesture capture");
Console.WriteLine("Gesture capture/finalization wiring passed.");

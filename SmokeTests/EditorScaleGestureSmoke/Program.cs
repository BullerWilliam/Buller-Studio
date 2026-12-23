using BullerStudio.Models;
using BullerStudio.Services;

void Check(bool ok, string description)
{
    if (!ok) throw new Exception(description);
}
var source = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "../../../../../MainWindow.xaml.cs"));
var start = source.IndexOf("private void SceneViewport_PreviewMouseMove(", StringComparison.Ordinal);
var end = source.IndexOf("var previousPosition =", start, StringComparison.Ordinal);
var handler = source[start..end];
Check(handler.Contains("scaleGesture.Apply(factor)") && !handler.Contains("Math.Abs(factor - 1)"), "Model scale drag does not apply the original snapshot at every pointer position, including factor one");
Console.WriteLine("Editor scale gesture wiring passed.");
var attachment = new SceneNode { Type = "Attachment", Position = [1, 0, 0] };
var a = new SceneNode { Type = "Part", Position = [2, 0, 0], Size = [2, 2, 2], Children = [attachment] };
var nested = new SceneNode { Type = "Model", Position = [2, 0, 0], ModelScale = 2, HasModelPivot = true, Children = [a] };
var group = new SceneNode { Type = "Model", Position = [2, 0, 0], Children = [nested] };
var b = new SceneNode { Type = "Part", Position = [-2, 0, 0], Size = [2, 2, 2] };
var gesture = new EditorScaleGesture([group, b, nested, a], [0, 0, 0]);
Check(gesture.Basis == 3, "Incorrect scale basis");
Check(!gesture.Apply(1), "Initial neutral pointer move changed data");
Check(gesture.Apply(2), "Scale factor two should change data");
Check(a.Position[0] == 4 && b.Position[0] == -4 && nested.Position[0] == 4 && group.Position[0] == 4, "Group positions must be transformed exactly once");
Check(a.Size[0] == 4 && b.Size[0] == 4 && attachment.Position[0] == 2 && nested.ModelScale == 4 && group.ModelScale == 2, "Incorrect sizes, local attachment or model scale");
Check(!gesture.Apply(2), "Same pointer position should not accumulate scale");
Check(gesture.Apply(.5f) && a.Position[0] == 1 && a.Size[0] == 1, "Changed pointer should be relative to initial position");
Check(gesture.Apply(1) && a.Position[0] == 2 && b.Position[0] == -2 && a.Size[0] == 2 && b.Size[0] == 2 &&
      attachment.Position[0] == 1 && nested.ModelScale == 2 && group.ModelScale == 1 && nested.HasModelPivot && !group.HasModelPivot,
      "Returning pointer to origin must exactly restore original data and pivot policy");
Check(!gesture.Apply(1), "Neutral pointer repetition must be a no-op");
var empty = new SceneNode { Type = "Model", Position = [5, 0, 0] };
var emptyGesture = new EditorScaleGesture([empty], [5, 0, 0]);
Check(emptyGesture.Apply(2) && empty.ModelScale == 2 && empty.Position[0] == 5, "Model scale alone must count as a change");
Check(emptyGesture.Apply(1) && empty.ModelScale == 1, "Model scale alone should restore");
Console.WriteLine("Editor scale gesture passed.");

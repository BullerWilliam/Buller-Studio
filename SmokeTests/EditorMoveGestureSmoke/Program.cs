using BullerStudio.Models;
#if HAS_MOVE
using BullerStudio.Services;
#endif
void Check(bool ok, string description) { if (!ok) throw new Exception(description); }
var source = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "../../../../../MainWindow.xaml.cs"));
var start = source.IndexOf("private void SceneViewport_PreviewMouseMove(", StringComparison.Ordinal);
var end = source.IndexOf("var previousPosition =", start, StringComparison.Ordinal);
Check(source[start..end].Contains("moveGesture.Apply(move)") && !source[start..end].Contains("SceneModelService.MoveTo"), "Model move must use starting snapshots instead of incremental MoveTo changing implicit pivots");
Console.WriteLine("Editor move gesture wiring passed.");
#if HAS_MOVE
var attachment = new SceneNode { Type = "Attachment", Position = [1,2,3], Rotation = [10,20,30] };
var a = new SceneNode { Type = "Part", Position = [2,3,4], Rotation = [5,6,7], Children = [attachment] };
var nested = new SceneNode { Type = "Model", Position = [5,6,7], Children = [a], HasModelPivot = true };
var group = new SceneNode { Type = "Model", Position = [99,98,97], Children = [nested] };
var b = new SceneNode { Type = "Part", Position = [-2,-3,-4] };
var gesture = new EditorMoveGesture([group,b,nested,a]);
Check(!gesture.Apply([0,0,0]), "Initial neutral pointer is a no-op");
Check(gesture.Apply([10,20,30]), "Move changed");
Check(a.Position.SequenceEqual(new float[]{12,23,34}) && nested.Position.SequenceEqual(new float[]{15,26,37}) && b.Position.SequenceEqual(new float[]{8,17,26}), "Every selected descendant moved once");
Check(!group.HasModelPivot && nested.HasModelPivot, "Implicit and explicit pivot policy preserved while moving");
Check(attachment.Position.SequenceEqual(new float[]{1,2,3}) && a.Rotation.SequenceEqual(new float[]{5,6,7}), "Local attachments and rotation unaffected");
Check(!gesture.Apply([10,20,30]), "Same snapped pointer no-op");
Check(gesture.Apply([-.25f, .5f, 0]), "New pointer delta");
Check(a.Position.SequenceEqual(new float[]{1.75f,3.5f,4}), "Move based on initial geometry");
Check(!gesture.Apply([float.NaN,0,0]), "Nonfinite position rejected");
Check(gesture.Apply([0,0,0]) && a.Position.SequenceEqual(new float[]{2,3,4}) && group.Position.SequenceEqual(new float[]{99,98,97}) && !group.HasModelPivot && nested.HasModelPivot, "Returning pointer restores exact raw pose and pivots");
Check(!gesture.Apply([0,0,0]), "Repeat neutral no-op");
var childPart = new SceneNode { Type = "Part", Position = [3,4,5] };
var rootPart = new SceneNode { Type = "Part", Position = [1,2,3], Children = [childPart] };
var single = new EditorMoveGesture([rootPart]);
Check(single.Apply([1,0,0]) && rootPart.Position.SequenceEqual(new float[]{2,2,3}) && childPart.Position.SequenceEqual(new float[]{3,4,5}), "Moving one BasePart does not move unselected world-space descendants");
Console.WriteLine("Editor move gesture passed.");
#endif

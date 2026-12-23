using BullerStudio.Models;
using BullerStudio.Services;
using System.Text.Json;

void Check(bool valid, string message)
{
    if (!valid) throw new Exception(message);
}
var project = new GameProject();
var parent = project.Workspace;
var model = new SceneNode { Type = "Model" };
var part = new SceneNode { Type = "Part" };
var humanoid = new SceneNode { Type = "Humanoid" };
model.Children.AddRange([part, humanoid]);
parent.Children.Add(model);
bool CanParent(SceneNode source, SceneNode destination) => GameProjectStore.CanParentNode(project, source, destination);
IEnumerable<SceneNode> Remaining() => GameProjectStore.Flatten(project);
var original = JsonSerializer.Serialize(project);
Check(!ModelUngroupEditor.TryUngroup(model, parent, CanParent, Remaining, out _), "Humanoid cannot be moved to Workspace");
Check(JsonSerializer.Serialize(project) == original, "Invalid ungroup changed project");
model.Children.Remove(humanoid);
Check(ModelUngroupEditor.TryUngroup(model, parent, CanParent, Remaining, out var moved) && moved.SequenceEqual([part]), "Ungroup of part should succeed");
Check(parent.Children.Contains(part) && !parent.Children.Contains(model), "Successful ungroup did not update hierarchy");
var outer = new SceneNode { Type = "Model" };
var inner = new SceneNode { Type = "Model" };
var h1 = new SceneNode { Type = "Humanoid" };
var h2 = new SceneNode { Type = "Humanoid" };
outer.Children.AddRange([h1, inner]);
inner.Children.Add(h2);
parent.Children.Add(outer);
original = JsonSerializer.Serialize(project);
Check(!ModelUngroupEditor.TryUngroup(inner, outer, CanParent, Remaining, out _) && JsonSerializer.Serialize(project) == original, "Duplicate humanoid accepted");
Console.WriteLine("Model ungroup hierarchy validation passed.");

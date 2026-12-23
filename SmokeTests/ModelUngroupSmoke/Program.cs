using BullerStudio.Models;
using BullerStudio.Services;
using System.Text.Json;

void Check(bool valid, string message)
{
    if (!valid) throw new Exception(message);
}
var parent = new SceneNode { Type = "Folder" };
var model = new SceneNode { Type = "Model" };
var before = new SceneNode { Type = "Part" };
var first = new SceneNode { Type = "Part" };
var second = new SceneNode { Type = "Humanoid" };
var after = new SceneNode { Type = "Part" };
var reference = new SceneNode { Type = "ObjectValue", ObjectValueId = model.Id };
var keep = new SceneNode { Type = "ObjectValue", ObjectValueId = first.Id };
var highlight = new SceneNode { Type = "Highlight", Adornee = model.Id };
var player = new SceneNode { Type = "Player", Character = model.Id };
parent.Children.AddRange([before, model, after, reference, keep, highlight, player]);
model.Children.AddRange([first, second]);
var original = JsonSerializer.Serialize(parent);
IEnumerable<SceneNode> Remaining() => parent.Children;
Check(!ModelUngroupEditor.TryUngroup(model, parent, (child, dest) => child.Type != "Humanoid", Remaining, out var failed), "Invalid parent allowed");
Check(failed.Length == 0 && JsonSerializer.Serialize(parent) == original, "Rejected ungroup changed hierarchy or references");
Check(ReferenceEquals(model.Children[0], first) && ReferenceEquals(model.Children[1], second), "Rollback replaced child instances");
Check(!ModelUngroupEditor.TryUngroup(new SceneNode { Type = "Model" }, parent, (_, _) => true, Remaining, out _), "Detached model allowed");
Check(ModelUngroupEditor.TryUngroup(model, parent, (child, dest) => child == first || dest.Children.Contains(first), Remaining, out var moved), "Valid ungroup failed");
Check(moved.SequenceEqual([first, second]) && parent.Children.SequenceEqual([before, first, second, after, reference, keep, highlight, player]), "Order or identities changed");
Check(model.Children.Count == 0 && reference.ObjectValueId == "" && highlight.Adornee == "" && player.Character == "" && keep.ObjectValueId == first.Id, "References incorrect");
var empty = new SceneNode { Type = "Model" };
parent.Children.Add(empty);
Check(ModelUngroupEditor.TryUngroup(empty, parent, (_, _) => false, Remaining, out var movedEmpty) && movedEmpty.Length == 0 && !parent.Children.Contains(empty), "Empty model ungroup failed");
Console.WriteLine("Model ungroup transaction passed.");

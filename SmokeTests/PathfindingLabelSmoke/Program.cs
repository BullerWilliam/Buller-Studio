using BullerStudio.Models;
using BullerStudio.Services;
using System.Text.Json;

var modifier = new SceneNode { Type = "PathfindingModifier", PathfindingModifierLabel = "Old", PathfindingLinkLabel = "untouched" };
var link = new SceneNode { Type = "PathfindingLink", PathfindingModifierLabel = "untouched", PathfindingLinkLabel = "Old" };
var snapshots = new List<string>();
void RecordEdit() => snapshots.Add(JsonSerializer.Serialize(new[] { modifier, link }));
if (!PathfindingLabelEditor.TryApply(modifier, "  Mud  ", RecordEdit) || snapshots.Count != 1
    || modifier.PathfindingModifierLabel != "  Mud  " || modifier.PathfindingLinkLabel != "untouched")
    throw new Exception("Modifier label edit was not recorded exactly.");
if (!PathfindingLabelEditor.TryApply(modifier, "  Mud  ", RecordEdit) || snapshots.Count != 1)
    throw new Exception("Repeated modifier commit records duplicate undo.");
if (!PathfindingLabelEditor.TryApply(link, "Bridge", RecordEdit) || snapshots.Count != 2
    || link.PathfindingLinkLabel != "Bridge" || link.PathfindingModifierLabel != "untouched")
    throw new Exception("Link label edit was not recorded exactly.");
if (!PathfindingLabelEditor.TryApply(link, "", RecordEdit) || snapshots.Count != 3 || link.PathfindingLinkLabel != "")
    throw new Exception("Clearing a link label must record the edit.");
var prior = JsonSerializer.Deserialize<SceneNode[]>(snapshots[1])!;
if (prior[0].PathfindingModifierLabel != "  Mud  " || prior[1].PathfindingLinkLabel != "Bridge")
    throw new Exception("Label snapshots do not retain the distinct edits.");
var part = new SceneNode { Type = "Part" };
if (PathfindingLabelEditor.TryApply(part, "wrong", RecordEdit) || snapshots.Count != 3)
    throw new Exception("Non-pathfinding node cannot edit a pathfinding label.");
Console.WriteLine("Pathfinding label edit transaction passed.");

using BullerStudio.Models;
using BullerStudio.Services;

void Check(bool valid, string message)
{
    if (!valid) throw new Exception(message);
}
var source = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "../../../../../MainWindow.xaml.cs"));
Check(source.Contains("EditorCloneReferences.Remap(clones, batchIds);"), "Multi-object duplicate leaves cross-root references pointing to originals");
Check(source.Contains("EditorCloneReferences.Remap(pasted, batchIds);"), "Multi-object paste leaves cross-root references pointing to originals");
Check(source.Contains("item.OriginalToSnapshotIds"), "Clipboard discards original IDs needed for cross-root references after cut");
var originalA = new SceneNode { Id = "a", Type = "Part" };
var originalB = new SceneNode { Id = "b", Type = "Part" };
var first = new SceneNode { Id = "a2", Type = "Part", Children = [new SceneNode { Type = "ObjectValue", ObjectValueId = originalB.Id }] };
var second = new SceneNode { Id = "b2", Type = "Part", Children = [new SceneNode { Type = "WeldConstraint", Part0 = "b2", Part1 = originalA.Id }, new SceneNode { Type = "ObjectValue", ObjectValueId = "outside" }] };
EditorCloneReferences.Remap([first, second], new Dictionary<string, string> { ["a"] = "a2", ["b"] = "b2" });
Check(first.Children[0].ObjectValueId == "b2" && second.Children[0].Part1 == "a2", "Cross-root duplication is not self-contained");
Check(second.Children[0].Part0 == "b2" && second.Children[1].ObjectValueId == "outside", "Internal or external links changed incorrectly");
for (var index = 0; index < 2; index++)
{
    var cloneA = $"pasteA{index}";
    var cloneB = $"pasteB{index}";
    var ids = new Dictionary<string, string>();
    EditorCloneReferences.MergeClipboardIds(ids, new Dictionary<string, string> { ["a"] = "snapA" }, new Dictionary<string, string> { ["snapA"] = cloneA });
    EditorCloneReferences.MergeClipboardIds(ids, new Dictionary<string, string> { ["b"] = "snapB", ["skipped"] = "snapSkipped" }, new Dictionary<string, string> { ["snapB"] = cloneB });
    var node = new SceneNode { ObjectValueId = "b", Part0 = "a", Part1 = "snapB", Attachment0 = "outside", Attachment1 = "skipped" };
    EditorCloneReferences.Remap([node], ids);
    Check(node.ObjectValueId == cloneB && node.Part0 == cloneA && node.Part1 == cloneB, "Paste did not compose original and snapshot IDs");
    Check(node.Attachment0 == "outside" && node.Attachment1 == "skipped", "Failed or external roots incorrectly remapped");
}
Console.WriteLine("Editor clone references passed.");

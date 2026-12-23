using BullerStudio.Models;
using BullerStudio.Services;

void Check(bool ok, string description)
{
    if (!ok) throw new Exception(description);
}
var source = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "../../../../../MainWindow.xaml.cs"));
var start = source.IndexOf("private void AnchorSelection_Click(", StringComparison.Ordinal);
var end = source.IndexOf("private void TerrainTools_Click(", start, StringComparison.Ordinal);
var handler = source[start..end];
Check(handler.Contains("selectedObjectIds.Select(FindSceneNode)") && handler.Contains("EditorAnchorSelection.Toggle("), "Anchor ribbon ignores multi-selection");
Check(handler.IndexOf("EditorAnchorSelection.Toggle(", StringComparison.Ordinal) < handler.IndexOf("RecordEdit();", StringComparison.Ordinal), "Anchor changes must precede undo snapshot");

var first = new SceneNode { Type = "Part", Anchored = true };
var second = new SceneNode { Type = "MeshPart", Anchored = false };
var third = new SceneNode { Type = "VehicleSeat", Anchored = false };
var nested = new SceneNode { Type = "Model", Children = [third] };
var group = new SceneNode { Type = "Model", Children = [nested, second] };
var unrelated = new SceneNode { Type = "Part", Anchored = false };
var text = new SceneNode { Type = "TextLabel" };
Check(EditorAnchorSelection.CollectParts([first, group, second, nested, text]).Length == 3, "Overlapping selected models and parts were not deduplicated");
Check(EditorAnchorSelection.Toggle([first, group, second, nested, text]) == true && first.Anchored && second.Anchored && third.Anchored && !unrelated.Anchored, "Mixed selection did not anchor all selected parts");
Check(EditorAnchorSelection.Toggle([first, group, second]) == false && !first.Anchored && !second.Anchored && !third.Anchored, "All-anchored selection did not unanchor together");
Check(EditorAnchorSelection.Toggle([text]) == null && EditorAnchorSelection.Toggle([]) == null, "Empty/nonpart selection should be a no-op");
Console.WriteLine("Editor anchor selection passed.");

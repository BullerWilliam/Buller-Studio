using BullerStudio.Models;
using BullerStudio.Services;

void Assert(bool condition, string message)
{
    if (!condition) throw new Exception(message);
}
var source = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "../../../../../MainWindow.xaml.cs"));
var start = source.IndexOf("private void DeleteSelected(", StringComparison.Ordinal);
var end = source.IndexOf("private bool IsDeletableSceneObject", start, StringComparison.Ordinal);
var delete = source[start..end];
var cleanup = delete.IndexOf("EditorDeleteReferences.Clear(GameProjectStore.Flatten(project), removedIds);", StringComparison.Ordinal);
Assert(cleanup >= 0 && cleanup < delete.IndexOf("RecordEdit();", StringComparison.Ordinal), "Deleted references must be cleared before recording the undo snapshot");
var camera = new SceneNode { Type = "Camera", Subject = "deleted-part", CameraMode = "Subject" };
var custom = new SceneNode { Type = "Camera", Subject = "deleted-part", CameraMode = "Custom" };
var other = new SceneNode { Type = "Camera", Subject = "kept", CameraMode = "Subject" };
var player = new SceneNode { Type = "Player", Character = "deleted-model" };
var keptPlayer = new SceneNode { Type = "Player", Character = "kept" };
var seat = new SceneNode { Type = "Seat", Occupant = "deleted-humanoid" };
var vehicle = new SceneNode { Type = "VehicleSeat", Occupant = "deleted-humanoid" };
var keptSeat = new SceneNode { Type = "Seat", Occupant = "kept" };
EditorDeleteReferences.Clear([camera, custom, other, player, keptPlayer, seat, vehicle, keptSeat], new HashSet<string>(StringComparer.Ordinal) { "deleted-part", "deleted-model", "deleted-humanoid" });
Assert(camera.Subject == "" && camera.CameraMode == "Custom", "Deleted camera subject leaves invalid tracking mode");
Assert(custom.Subject == "" && custom.CameraMode == "Custom", "Custom camera retains dangling subject");
Assert(other.Subject == "kept" && other.CameraMode == "Subject", "Unrelated camera changed");
Assert(player.Character == "" && keptPlayer.Character == "kept", "Player character reference cleanup wrong");
Assert(seat.Occupant == "" && vehicle.Occupant == "" && keptSeat.Occupant == "kept", "Seat occupant reference cleanup wrong");
Console.WriteLine("Editor deletion reference cleanup passed.");

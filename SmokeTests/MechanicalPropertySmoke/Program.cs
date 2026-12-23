using BullerStudio.Models;
using BullerStudio.Services;
using System.Globalization;
using System.Text.Json;

CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("da-DK");

void Check(SceneNode model, string property, string input, bool valid, bool changed, string canonical)
{
    var before = JsonSerializer.Serialize(model);
    if (MechanicalPropertyEditor.TryApply(model, property, input, out var actualChanged) != valid || actualChanged != changed)
        throw new Exception($"Unexpected result for {property}: {input}");
    if (!changed && before != JsonSerializer.Serialize(model))
        throw new Exception("Unchanged property altered the model.");
    if (MechanicalPropertyEditor.Format(model, property) != canonical)
        throw new Exception("Incorrect displayed value.");
    var restored = JsonSerializer.Deserialize<SceneNode>(JsonSerializer.Serialize(model))!;
    if (MechanicalPropertyEditor.Format(restored, property) != canonical)
        throw new Exception("Value lost on serialization.");
}

foreach (var (property, max) in new[] { ("MaxSpeed", 10000f), ("Torque", 1000000f), ("TurnSpeed", 1000f) })
{
    var model = new SceneNode { Type = "VehicleSeat", VehicleSeatMaxSpeed = 4, VehicleSeatTorque = 4, VehicleSeatTurnSpeed = 4 };
    foreach (var invalid in new[] { "", "wrong", "NaN", "Infinity", "-Infinity", "1e90", "4,5" })
        Check(model, property, invalid, false, false, "4");
    Check(model, property, "4", true, false, "4");
    Check(model, property, " 4.5e0 ", true, true, "4.5");
    Check(model, property, "1e9", true, true, max.ToString(CultureInfo.InvariantCulture));
    Check(model, property, "1e10", true, false, max.ToString(CultureInfo.InvariantCulture));
    Check(model, property, "-4", true, true, "0");
    Check(model, property, "-9", true, false, "0");
    if (property != "MaxSpeed" && model.VehicleSeatMaxSpeed != 4 ||
        property != "Torque" && model.VehicleSeatTorque != 4 ||
        property != "TurnSpeed" && model.VehicleSeatTurnSpeed != 4)
        throw new Exception("Unrelated property changed.");
}

var tool = new SceneNode { Type = "Tool", GripPosition = [1, 2, 3], GripRotation = [1, 2, 3] };
foreach (var property in new[] { "GripPosition", "GripRotation" })
{
    foreach (var invalid in new[] { "", "1, 2", "1, 2, 3, 4", "1, NaN, 3", "1, 2, Infinity", "1, 2, 1e99" })
        Check(tool, property, invalid, false, false, "1, 2, 3");
    Check(tool, property, "1 2 3", true, false, "1, 2, 3");
    Check(tool, property, "1.5, 2, 3", true, true, "1.5, 2, 3");
}
Check(tool, "GripRotation", "999999, -999999, 360", true, true, "360000, -360000, 360");
Check(tool, "GripRotation", "999998, -999998, 360", true, false, "360000, -360000, 360");
if (!tool.GripPosition.SequenceEqual(new float[] { 1.5f, 2, 3 })) throw new Exception("Position altered by rotation.");
Check(tool, "GripPosition", "999999, -999999, 0", true, true, "999999, -999999, 0");
var unrelated = new SceneNode { Type = "Part" };
if (MechanicalPropertyEditor.Format(unrelated, "MaxSpeed") is not null || MechanicalPropertyEditor.TryApply(unrelated, "MaxSpeed", "2", out var changed) || changed)
    throw new Exception("Unsupported property handled.");
Console.WriteLine("Mechanical property editor passed.");

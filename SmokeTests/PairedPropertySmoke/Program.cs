using System.Globalization;
using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("da-DK");

void Check(SceneNode node, string property, string input, bool valid, bool changed, bool linked, string expected)
{
    var before = JsonSerializer.Serialize(node);
    if (PairedPropertyEditor.TryApply(node, property, input, out var actualChanged, out var actualLinked) != valid ||
        actualChanged != changed || actualLinked != linked)
        throw new Exception($"Unexpected result for {property}: {input}");
    if (!changed && before != JsonSerializer.Serialize(node)) throw new Exception("Unexpected mutation.");
    if (PairedPropertyEditor.Format(node, property) != expected)
        throw new Exception($"Wrong text: {PairedPropertyEditor.Format(node, property)}, expected {expected}");
    var restored = JsonSerializer.Deserialize<SceneNode>(JsonSerializer.Serialize(node))!;
    if (PairedPropertyEditor.Format(restored, property) != expected) throw new Exception("Round trip failed.");
}

var particle = new SceneNode { Type = "ParticleEmitter", SpeedRange = [0, 10], LifetimeRange = [1, 2], SpreadAngle = [0, 5] };
foreach (var invalid in new[] { "", "1", "1, 2, 3", "NaN, 1", "1, Infinity", "-1e99, 2" })
    Check(particle, "Speed", invalid, false, false, false, "0, 10");
Check(particle, "Speed", "150, -8", true, true, false, "100, 100");
Check(particle, "Speed", "151, 2", true, false, false, "100, 100");
Check(particle, "Lifetime", "2.5 0", true, true, false, "2.5, 2.5");
Check(particle, "SpreadAngle", "400 -1", true, true, false, "360, 0");

var linear = new SceneNode { Type = "LinearVelocity", PlaneVelocity = [0, 0], MaxPlanarAxesForce = [1, 1] };
Check(linear, "PlaneVelocity", "-15000 0.5", true, true, false, "-10000, 0.5");
Check(linear, "MaxPlanarAxesForce", "-5, 1e9", true, true, false, "0, 1000000");
Check(linear, "MaxPlanarAxesForce", "-6, 1e10", true, false, false, "0, 1000000");

var constraint = new SceneNode { Type = "UISizeConstraint", MinSize = [10, 20], MaxSize = [50, 60] };
Check(constraint, "MinSize", "70, 30", true, true, true, "70, 30");
if (PairedPropertyEditor.Format(constraint, "MaxSize") != "70, 60") throw new Exception("Linked bound did not rise.");
Check(constraint, "MinSize", "70 30", true, false, false, "70, 30");
Check(constraint, "MaxSize", "1, 10", true, true, false, "70, 30");
Check(constraint, "MaxSize", "-1, 6", true, false, false, "70, 30");
Check(constraint, "MaxSize", "NaN, 30", false, false, false, "70, 30");
if (PairedPropertyEditor.Format(constraint, "Speed") is not null) throw new Exception("Handled unsupported property.");
Console.WriteLine("Paired property editor passed.");

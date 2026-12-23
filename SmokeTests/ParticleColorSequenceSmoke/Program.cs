using BullerStudio.Models;
using BullerStudio.Services;
using System.Globalization;
using System.Text.Json;

CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("da-DK");
foreach (var type in new[] { "ParticleEmitter", "Trail" })
{
    var node = new SceneNode { Type = type, Color = "#000000", ColorSequence = [new(0, "#FF0000"), new(.33333334f, "#abcdef"), new(1, "#FFFFFF")] };
    var before = JsonSerializer.Serialize(node);
    if (!ParticleColorSequenceEditor.Handles(node, "Color") || !ParticleColorSequenceEditor.TryApply(node, ParticleColorSequenceEditor.Format(node), out var changed) || changed || JsonSerializer.Serialize(node) != before)
        throw new Exception("Unchanged color field rewrote the sequence or fallback.");
    foreach (var invalid in new[] { "invalid", "#12", "0:#FF0000, 0.1:#12345X, 1:#FFFFFF", "0:#FFFFFF, 1:#FFFFFF, 0.5:#000000" })
        if (ParticleColorSequenceEditor.TryApply(node, invalid, out changed) || changed || JsonSerializer.Serialize(node) != before)
            throw new Exception("Invalid color input mutated the model.");
    const string sequence = "0:#00FF00, 0.4:#112233, 1:#000000";
    if (!ParticleColorSequenceEditor.TryApply(node, sequence, out changed) || !changed || ParticleColorSequenceEditor.Format(node) != sequence || node.Color != "#00FF00")
        throw new Exception("Color sequence edit failed.");
    if (!ParticleColorSequenceEditor.TryApply(node, "#abcDEF", out changed) || !changed || node.Color != "#ABCDEF" || node.ColorSequence.Count != 0)
        throw new Exception("Uniform color replacement failed.");
    if (!ParticleColorSequenceEditor.TryApply(node, "#abcdef", out changed) || changed) throw new Exception("Equivalent uniform value changed model.");
}
if (ParticleColorSequenceEditor.Handles(new SceneNode { Type = "Part" }, "Color")) throw new Exception("Wrong color route.");
Console.WriteLine("Particle and trail color sequence editor passed.");

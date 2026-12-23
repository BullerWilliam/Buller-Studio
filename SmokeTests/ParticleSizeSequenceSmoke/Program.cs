using System.Globalization;
using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("da-DK");
foreach (var (type, property) in new[] { ("ParticleEmitter", "Size"), ("Trail", "WidthScale") })
{
    var node = new SceneNode { Type = type };
    if (!ParticleSizeSequenceEditor.Handles(node, property) || ParticleSizeSequenceEditor.Handles(node, "Transparency")) throw new Exception("Sequence property routing failed.");
    var text = "0:0, 0.33333334:0.5:0.125, 1:1";
    if (!ParticleSizeSequenceEditor.TryApply(node, text, out var changed) || !changed || ParticleSizeSequenceEditor.Format(node) != text) throw new Exception("Sequence editing failed.");
    var before = JsonSerializer.Serialize(node);
    if (!ParticleSizeSequenceEditor.TryApply(node, text, out changed) || changed || JsonSerializer.Serialize(node) != before) throw new Exception("Unchanged sequence changed model.");
    foreach (var invalid in new[] { "NaN", "Infinity", "invalid", "0:0, .9:0, .4:1, 1:1" })
        if (ParticleSizeSequenceEditor.TryApply(node, invalid, out changed) || changed || JsonSerializer.Serialize(node) != before) throw new Exception("Invalid input changed model.");
    if (!ParticleSizeSequenceEditor.TryApply(node, "0.75", out changed) || !changed || ParticleSizeSequenceEditor.Format(node) != "0.75") throw new Exception("Uniform replacement failed.");
    if (!ParticleSizeSequenceEditor.TryApply(node, "200", out changed) || !changed || ParticleSizeSequenceEditor.Format(node) != (type == "Trail" ? "1" : "100")) throw new Exception("Scalar range clamp failed.");
}
if (ParticleSizeSequenceEditor.Handles(new SceneNode { Type = "Part" }, "Size")) throw new Exception("Part size misrouted.");
Console.WriteLine("Particle size and trail width sequence editor passed.");

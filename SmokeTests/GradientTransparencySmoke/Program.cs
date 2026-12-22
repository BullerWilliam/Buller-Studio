using System.Globalization;
using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("da-DK");
var node = new SceneNode { Type = "UIGradient", Transparency = .6251234f };
foreach (var type in new[] { "UIGradient", "ParticleEmitter", "Trail" })
    if (!TransparencySequenceEditor.IsSequenceProperty(new SceneNode { Type = type }, "Transparency"))
        throw new Exception("Sequence property wrongly routed to numeric-only validation.");
if (TransparencySequenceEditor.IsSequenceProperty(new SceneNode { Type = "Part" }, "Transparency") || TransparencySequenceEditor.IsSequenceProperty(node, "Size"))
    throw new Exception("Scalar-only property wrongly routed to sequence editor.");
var before = JsonSerializer.Serialize(node);
var text = TransparencySequenceEditor.Format(node);
if (text.Contains(':') || !TransparencySequenceEditor.TryApply(node, text, out var changed) || changed || before != JsonSerializer.Serialize(node))
    throw new Exception("Opening and committing uniform transparency changed the gradient.");
node.TransparencySequence = [new(0, .2f), new(.33333334f, .5f, .125f), new(1, .9f)];
var sequence = node.TransparencySequence.ToArray();
text = TransparencySequenceEditor.Format(node);
if (text != "0:0.2, 0.33333334:0.5:0.125, 1:0.9") throw new Exception("Sequence representation lost precision.");
foreach (var invalid in new[] { "NaN", "Infinity", "bad", "0,5", text })
{
    if (TransparencySequenceEditor.TryApplyUniform(node, invalid) || !sequence.SequenceEqual(node.TransparencySequence))
        throw new Exception("Invalid uniform value changed sequence.");
}
if (!TransparencySequenceEditor.TryApply(node, text, out changed) || changed || !sequence.SequenceEqual(node.TransparencySequence)) throw new Exception("Unchanged sequence changed model.");
if (!TransparencySequenceEditor.TryApply(node, "0:0.1, 0.3:0.4:0.1, 1:1", out changed) || !changed || node.TransparencySequence.Count != 3 || node.TransparencySequence[1] != new ParticleNumberKeypoint(.3f, .4f, .1f)) throw new Exception("Actual sequence parse failed.");
var sequenceBefore = JsonSerializer.Serialize(node);
if (TransparencySequenceEditor.TryApply(node, "0:0, .9:0, .4:1, 1:1", out changed) || changed || JsonSerializer.Serialize(node) != sequenceBefore) throw new Exception("Invalid sequence mutated model.");
if (!TransparencySequenceEditor.TryApplyUniform(node, "0.75") || node.Transparency != .75f || node.TransparencySequence.Count != 0)
    throw new Exception("Intentional uniform value did not replace sequence.");
if (!TransparencySequenceEditor.TryApplyUniform(node, "-1") || node.Transparency != 0 || !TransparencySequenceEditor.TryApplyUniform(node, "2") || node.Transparency != 1)
    throw new Exception("Transparency range clamp regressed.");
Console.WriteLine("Gradient transparency editor round-trip passed.");

using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var node = new SceneNode { Type = "UIGradient", StartColor = "#000000", EndColor = "#FFFFFF", ColorSequence = [new(0, "#000000"), new(.33333334f, "#123456"), new(1, "#FFFFFF")] };
var before = JsonSerializer.Serialize(node);
if (!GradientColorEditor.TryApplyEndpoint(node, true, GradientColorEditor.GetEndpoint(node, true), out var changed) || changed || JsonSerializer.Serialize(node) != before)
    throw new Exception("Unchanged endpoint commit destroyed gradient sequence.");
if (!GradientColorEditor.TryApplyEndpoint(node, false, "#ffffff", out changed) || changed || JsonSerializer.Serialize(node) != before)
    throw new Exception("Equivalent endpoint commit altered model.");
foreach (var invalid in new[] { "red", "#123", "#1234567", "#12345g", "" })
    if (GradientColorEditor.TryApplyEndpoint(node, true, invalid, out changed) || changed || JsonSerializer.Serialize(node) != before)
        throw new Exception("Invalid endpoint changed gradient.");
var middle = node.ColorSequence[1];
if (!GradientColorEditor.TryApplyEndpoint(node, true, "#abcdef", out changed) || !changed || node.ColorSequence.Count != 3 || node.StartColor != "#ABCDEF" || node.ColorSequence[0].Value != "#ABCDEF" || node.ColorSequence[1] != middle)
    throw new Exception("Start edit failed to preserve middle keypoint.");
if (!GradientColorEditor.TryApplyEndpoint(node, false, "#aa0000", out changed) || !changed || node.ColorSequence[^1] != new ParticleColorKeypoint(1, "#AA0000") || node.ColorSequence[1] != middle || node.EndColor != "#AA0000")
    throw new Exception("End edit failed to preserve middle keypoint.");
node.StartColor = "#000000";
if (GradientColorEditor.GetEndpoint(node, true) != "#ABCDEF") throw new Exception("Stale alias should not override effective sequence endpoint.");
node.ColorSequence = [];
if (!GradientColorEditor.TryApplyEndpoint(node, true, "#112233", out changed) || !changed || node.ColorSequence.Count != 0 || node.StartColor != "#112233")
    throw new Exception("Legacy two-endpoint gradient changed representation.");
Console.WriteLine("Gradient color endpoint editor round-trip passed.");

using BullerStudio.Models;
using BullerStudio.Services;
using System.Text.Json;

foreach (var (type, property) in new[] { ("TextLabel", "Text"), ("TextButton", "Text"), ("TextBox", "Text"), ("TextBox", "PlaceholderText"), ("ProximityPrompt", "ActionText"), ("ProximityPrompt", "ObjectText") })
{
    var model = new SceneNode { Type = type, Text = "  old text  ", PlaceholderText = "  old hint  ", ActionText = "  old action  ", ObjectText = "  old object  " };
    string Read(SceneNode node) => property switch { "Text" => node.Text, "PlaceholderText" => node.PlaceholderText, "ActionText" => node.ActionText, _ => node.ObjectText };
    var before = JsonSerializer.Serialize(model);
    if (!LiteralTextPropertyEditor.TryApply(model, property, Read(model), out var changed) || changed || JsonSerializer.Serialize(model) != before)
        throw new Exception("Unchanged property altered model or requested undo.");
    foreach (var literal in new[] { "  Æble  ", " ", "", "\t padded\t", "line\nnext" })
    {
        var old = JsonSerializer.Deserialize<SceneNode>(JsonSerializer.Serialize(model))!;
        if (!LiteralTextPropertyEditor.TryApply(model, property, literal, out changed) || !changed || Read(model) != literal)
            throw new Exception("Literal text edit lost characters.");
        var restored = JsonSerializer.Deserialize<SceneNode>(JsonSerializer.Serialize(model))!;
        if (Read(restored) != literal) throw new Exception("Literal value lost during save/reload.");
        if (property != "Text" && old.Text != restored.Text || property != "PlaceholderText" && old.PlaceholderText != restored.PlaceholderText || property != "ActionText" && old.ActionText != restored.ActionText || property != "ObjectText" && old.ObjectText != restored.ObjectText)
            throw new Exception("Unrelated property changed.");
    }
}
var part = new SceneNode { Type = "Part" };
if (LiteralTextPropertyEditor.TryApply(part, "Text", "wrong", out var unsupported) || unsupported)
    throw new Exception("Unsupported property handled.");
Console.WriteLine("Literal text property editor passed.");

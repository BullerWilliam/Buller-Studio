using BullerStudio.Models;
using BullerStudio.Services;
using System.Globalization;
using System.Text.Json;

CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("da-DK");
var node = new SceneNode { Type = "Frame", PositionScale = [0.33333334f, -0.004f], Position = [0.125f, -15.6789f, 0] };
var box = GuiUDimEditorText.GuiUDim2Text(node.Position, node.PositionScale);
var parsed = GuiUDimEditorText.ParseGuiUDim2(box)!;
if (!parsed.SequenceEqual(new[] { node.PositionScale[0], node.Position[0], node.PositionScale[1], node.Position[1] }))
    throw new Exception($"Opening and committing an unchanged Position loses precision: {box}");
var previous = JsonSerializer.Serialize(node);
node.PositionScale = [parsed[0], parsed[2]];
node.Position = [parsed[1], parsed[3], node.Position[2]];
if (JsonSerializer.Serialize(node) != previous)
    throw new Exception("Unchanged property commit changes the serialized project.");
foreach (var value in new[] { new[] { 0.001f, -0.12345678f }, new[] { 0.5f, 12f }, new[] { float.Epsilon, float.MaxValue } })
{
    var formatted = GuiUDimEditorText.GuiUDimText(value);
    if (!value.SequenceEqual(GuiUDimEditorText.ParseGuiUDim(formatted)!))
        throw new Exception($"Opening and committing an unchanged UDim loses precision: {formatted}");
}
if (!GuiUDimEditorText.ParseGuiUDim2("10, 20")!.SequenceEqual(new float[] { 0, 10, 0, 20 })
    || !GuiUDimEditorText.ParseGuiUDim("10")!.SequenceEqual(new float[] { 0, 10 })
    || GuiUDimEditorText.ParseGuiUDim("NaN, 0") is not null
    || GuiUDimEditorText.ParseGuiUDim2("0.2, 1, Infinity, 4") is not null)
    throw new Exception("UDim shorthand or invalid-value handling regressed.");
Console.WriteLine("GUI UDim formatting and unchanged commit regression passed.");

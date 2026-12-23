using BullerStudio.Models;
using BullerStudio.Services;
using System.Text.Json;

void Check(bool valid, string message)
{
    if (!valid) throw new Exception(message);
}
var parent = new SceneNode { Type = "Folder" };
var first = new SceneNode { Type = "Part" };
var untouched = new SceneNode { Type = "Part" };
var last = new SceneNode { Type = "Part" };
var model = new SceneNode { Type = "Model" };
parent.Children.AddRange([first, untouched, last]);
var snapshot = JsonSerializer.Serialize(parent);
Check(!ModelGroupEditor.TryGroup(parent, [last, first], model, (child, dest) => child != model), "Rejected model parent accepted");
Check(JsonSerializer.Serialize(parent) == snapshot, "Rejected parent changed hierarchy");
Check(!ModelGroupEditor.TryGroup(parent, [last, first], model, (child, dest) => child != last), "Invalid child accepted");
Check(JsonSerializer.Serialize(parent) == snapshot && model.Children.Count == 0, "Invalid child did not roll back");
Check(!ModelGroupEditor.TryGroup(parent, [first,last], model, (child, dest) => child != model || model.Children.Count == 0), "Final subtree rejected");
Check(JsonSerializer.Serialize(parent) == snapshot && model.Children.Count == 0, "Invalid final subtree did not roll back");
Check(ModelGroupEditor.TryGroup(parent,[last,first],model,(_,_)=>true), "Valid group failed");
Check(parent.Children.SequenceEqual([model,untouched]) && model.Children.SequenceEqual([first,last]), "Grouping changed sibling or child order");
Console.WriteLine("Model group transaction passed.");

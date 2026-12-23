using BullerStudio.Models;
using BullerStudio.Services;
using System.Text.Json;

void Check(bool valid, string message)
{
    if (!valid) throw new Exception(message);
}
var project = new GameProject();
var terrain = new SceneNode { Type = "Terrain" };
project.Workspace.Children.Add(terrain);
var cell = new SceneNode { Type = "Part" };
terrain.Children.Add(cell);
bool CanParent(SceneNode source, SceneNode destination) => GameProjectStore.CanParentNode(project, source, destination);
Check(CanParent(cell, terrain), "Baseline terrain cell is not legal");
var snapshot = JsonSerializer.Serialize(project);
Check(!ModelGroupEditor.TryGroup(terrain,[cell],new SceneNode { Type="Model" },CanParent), "Grouping terrain cell accepted illegal Model parent");
Check(JsonSerializer.Serialize(project)==snapshot, "Rejected terrain group changed project");
var a = new SceneNode { Type="Part" };
var b = new SceneNode { Type="Part" };
project.Workspace.Children.AddRange([a,b]);
var model = new SceneNode { Type="Model" };
Check(ModelGroupEditor.TryGroup(project.Workspace,[b,a],model,CanParent), "Valid workspace group failed");
Check(model.Children.SequenceEqual([a,b]) && project.Workspace.Children.Contains(model), "Wrong group order");
Console.WriteLine("Model grouping hierarchy validation passed.");

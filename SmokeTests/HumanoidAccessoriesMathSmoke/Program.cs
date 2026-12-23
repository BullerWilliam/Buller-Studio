using BullerStudio.Models;
using BullerStudio.Services;

var humanoid = new SceneNode { Type = "Humanoid" };
var hat = new SceneNode { Type = "Accessory" };
var unattached = new SceneNode { Type = "Accessory" };
var nested = new SceneNode { Type = "Folder", Children = [new SceneNode { Type = "Accessory" }] };
var shirt = new SceneNode { Type = "Shirt" };
var model = new SceneNode { Type = "Model", Children = [humanoid, hat, nested, shirt, unattached] };
var snapshot = HumanoidAccessories.Snapshot(humanoid, model);
if (!snapshot.SequenceEqual(new[] { hat, unattached })) throw new Exception("Only direct character accessories must be included.");
model.Children.Remove(hat);
if (snapshot.Length != 2 || !HumanoidAccessories.Snapshot(humanoid, model).SequenceEqual(new[] { unattached }))
    throw new Exception("Snapshot changed or subsequent lookup stale.");
if (HumanoidAccessories.Snapshot(humanoid, null).Length != 0 ||
    HumanoidAccessories.Snapshot(humanoid, new SceneNode { Type = "Model", Children = [hat] }).Length != 0 ||
    HumanoidAccessories.Snapshot(shirt, model).Length != 0)
    throw new Exception("Invalid receiver accepted.");
Console.WriteLine("HUMANOID_ACCESSORIES_SELECTION_OK");

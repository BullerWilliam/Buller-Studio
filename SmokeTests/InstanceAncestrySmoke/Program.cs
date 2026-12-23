using BullerStudio.Models;
using BullerStudio.Services;

var workspace = new SceneNode { Name = "Workspace" };
var branch = new SceneNode { Name = "Model" };
var leaf = new SceneNode { Name = "Hello, world" };
var parents = new Dictionary<SceneNode, SceneNode> { [branch] = workspace, [leaf] = branch };
SceneNode? Parent(SceneNode node) => parents.GetValueOrDefault(node);
string Name(SceneNode node) => node.Name;
if (InstanceAncestry.FullName(leaf, Parent, Name) != "Workspace.Model.Hello, world"
    || !InstanceAncestry.IsBelow(leaf, workspace, Parent) || InstanceAncestry.IsBelow(leaf, leaf, Parent)
    || InstanceAncestry.IsBelow(leaf, new SceneNode { Id = branch.Id }, Parent)) throw new Exception("Attached hierarchy mismatch.");
parents.Remove(branch);
if (InstanceAncestry.FullName(leaf, Parent, Name) != "Model.Hello, world"
    || InstanceAncestry.IsBelow(leaf, workspace, Parent) || !InstanceAncestry.IsBelow(leaf, branch, Parent))
    throw new Exception("Detached hierarchy mismatch.");
Console.WriteLine("Instance ancestry portable tests passed.");

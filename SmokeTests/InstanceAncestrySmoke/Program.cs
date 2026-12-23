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
var duplicate = new SceneNode { Name = leaf.Name };
var candidates = new[] { leaf, duplicate };
if (!ReferenceEquals(InstanceAncestry.FirstNamed(candidates, "Pending", item => item == leaf ? "Pending" : item.Name, _ => true), leaf)
    || InstanceAncestry.FirstNamed(candidates, leaf.Id, Name, _ => true) is not null
    || InstanceAncestry.FirstNamed(candidates, "hello, world", Name, _ => true) is not null
    || !ReferenceEquals(InstanceAncestry.FirstNamed(candidates, leaf.Name, Name, item => item != leaf), duplicate))
    throw new Exception("Instance name lookup mismatch.");
if (!ReferenceEquals(InstanceAncestry.WaitChild(candidates, "Pending", item => item == leaf ? "Pending" : item.Name, _ => true, false), leaf)
    || InstanceAncestry.WaitChild(candidates, leaf.Id, Name, _ => true, false) is not null
    || !ReferenceEquals(InstanceAncestry.WaitChild(candidates, leaf.Id, Name, _ => true, true), leaf)
    || InstanceAncestry.WaitChild(candidates, leaf.Name, Name, _ => false, false) is not null)
    throw new Exception("WaitForChild direct lookup mismatch.");
Console.WriteLine("Instance ancestry portable tests passed.");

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
foreach (var (type, ancestors, unrelated) in new (string, string[], string[])[]
{
    ("UIListLayout", ["UILayout", "UIGridStyleLayout", "UIComponent", "UIBase", "Instance"], ["UIConstraint", "GuiObject"]),
    ("UIGridLayout", ["UILayout", "UIGridStyleLayout", "UIBase"], ["GuiBase"]),
    ("UIPageLayout", ["UILayout", "UIGridStyleLayout", "UIBase"], ["UIConstraint"]),
    ("UITableLayout", ["UILayout", "UIGridStyleLayout", "UIBase"], ["UIConstraint"]),
    ("UISizeConstraint", ["UIConstraint", "UIComponent", "UIBase"], ["UILayout"]),
    ("UITextSizeConstraint", ["UIConstraint", "UIComponent", "UIBase"], ["UILayout"]),
    ("UIAspectRatioConstraint", ["UIConstraint", "UIComponent", "UIBase"], ["UILayout"]),
    ("UIDragDetector", ["UIComponent", "UIBase"], ["UILayout", "GuiObject"]),
    ("UICorner", ["UIComponent", "UIBase"], ["UILayout", "UIConstraint"]),
    ("TextButton", ["GuiButton", "GuiObject", "GuiBase2d", "GuiBase"], ["UIComponent", "LayerCollector"]),
    ("ImageButton", ["GuiButton", "GuiObject", "GuiBase2d", "GuiBase"], ["SurfaceGuiBase"]),
    ("TextLabel", ["GuiObject", "GuiBase2d", "GuiBase"], ["GuiButton"]),
    ("SurfaceGui", ["SurfaceGuiBase", "LayerCollector", "GuiBase2d", "GuiBase"], ["GuiObject"]),
    ("ScreenGui", ["LayerCollector", "GuiBase2d", "GuiBase"], ["SurfaceGuiBase"]),
    ("BillboardGui", ["LayerCollector", "GuiBase2d", "GuiBase"], ["SurfaceGuiBase"]),
    ("Folder", ["Instance"], ["GuiBase", "UIBase", "UIConstraint", "GuiButton"])
})
{
    var node = new SceneNode { Type = type };
    if (!InstanceClassHierarchy.IsA(node, type) || ancestors.Any(parent => !InstanceClassHierarchy.IsA(node, parent))
        || unrelated.Any(parent => InstanceClassHierarchy.IsA(node, parent)))
        throw new Exception($"Class hierarchy mismatch for {type}.");
}
Console.WriteLine("UI inheritance portable tests passed.");

using BullerStudio.Models;
using BullerStudio.Services;

void Check(bool valid, string message)
{
    if (!valid) throw new Exception(message);
}
var source = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "../../../../../MainWindow.xaml.cs"));
Check(source.Contains("if (selected?.Id != id) return;"), "Delayed explorer retry can replace a newer tree selection");
Check(source.Contains("ExplorerSelectionPath.Find(parent.Items.OfType<SceneNode>(), id)"), "Selection traverses and expands unrelated WPF tree items");
Check(source.Contains("parent.Children.Add(scriptNode);\n            SelectOnly(scriptNode);") && source.Contains("parent.Children.Add(node);\n        SelectOnly(node);"), "Newly inserted nodes must become logical selection before tree synchronization");
var unrelated = new SceneNode { Name = "Folder" };
var root = new SceneNode { Name = "Workspace" };
var branch = new SceneNode { Name = "Folder" };
var leaf = new SceneNode { Name = "Folder" };
branch.Children.Add(leaf);
root.Children.Add(unrelated);
root.Children.Add(branch);
Check(ExplorerSelectionPath.Find([root], leaf.Id).SequenceEqual([root, branch, leaf]), "Path not exact hierarchy");
Check(ExplorerSelectionPath.Find([root], root.Id).SequenceEqual([root]), "Root path wrong");
Check(ExplorerSelectionPath.Find([root], "absent").Count == 0, "Missing node returned a path");
leaf.IsExplorerVisible = false;
Check(ExplorerSelectionPath.Find([root], leaf.Id).Count == 0, "Hidden leaf selected");
leaf.IsExplorerVisible = true;
branch.IsExplorerVisible = false;
Check(ExplorerSelectionPath.Find([root], leaf.Id).Count == 0, "Hidden ancestor expanded");
Console.WriteLine("Explorer selection path passed.");

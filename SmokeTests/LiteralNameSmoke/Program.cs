using BullerStudio.Models;
using BullerStudio.Services;
using System.Text.Json;

var project = new GameProject();
foreach (var type in new[] { "Part", "Script", "LocalScript", "ModuleScript" })
{
    var node = new SceneNode { Type = type, Name = "  Panel  " };
    project.Workspace.Children.Add(node);
    GameScript? script = type == "Part" ? null : new GameScript { Id = node.Id, Name = node.Name };
    if (script is not null) project.Scripts.Add(script);
    var before = JsonSerializer.Serialize(project);
    if (!LiteralInstanceNameEditor.TryApply(project, node, node.Name, out var changed, out _) || changed || JsonSerializer.Serialize(project) != before)
        throw new Exception("Unchanged name lost intentional whitespace.");
    foreach (var invalid in new[] { "", "  ", "\t" })
        if (LiteralInstanceNameEditor.TryApply(project, node, invalid, out changed, out _) || changed || JsonSerializer.Serialize(project) != before)
            throw new Exception("Invalid name changed the project.");
    const string rename = "  Æble Panel  ";
    if (!LiteralInstanceNameEditor.TryApply(project, node, rename, out changed, out var scriptResult) || !changed || node.Name != rename
        || scriptResult != script || (script is not null && script.Name != rename))
        throw new Exception("Literal rename or script name synchronization failed.");
    var restored = JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(project))!;
    if (restored.Workspace.Children.Single(item => item.Id == node.Id).Name != rename ||
        (script is not null && restored.Scripts.Single(item => item.Id == node.Id).Name != rename))
        throw new Exception("Literal name did not survive project serialization.");
}
if (LiteralInstanceNameEditor.TryApply(project, project.Workspace, "New", out var rootChanged, out _) || rootChanged || project.Workspace.Name != "Workspace")
    throw new Exception("Protected service name was changed.");
Console.WriteLine("Literal instance name editing passed.");

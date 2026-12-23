using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var script = new GameScript { Source = """
    local part = Instance.new("Part", workspace)
    part.Name = "AdornmentMetadataPart"
    for _,className in ipairs({"SelectionBox","SelectionSphere","ForceField"}) do
        local root = Instance.new(className, part)
        local folder = Instance.new("Folder", root)
        folder.Name = "Visible"
        local inner = Instance.new("Folder", folder)
        inner.Name = "Nested"
        assert(folder.Parent == root and root.Visible == true and root:FindFirstChild("Visible") == folder)
        assert(inner.Parent == folder)
        local nonmetadata = Instance.new("Part")
        nonmetadata:SetProperty("Parent", root)
        assert(nonmetadata.Parent == nil)
        nonmetadata:SetProperty("Parent", inner)
        assert(nonmetadata.Parent == nil)
        local invalid = Instance.new("Folder")
        nonmetadata:SetProperty("Parent", invalid)
        assert(nonmetadata.Parent == invalid)
        invalid:SetProperty("Parent", folder)
        assert(invalid.Parent == nil)
        root:SetProperty("Parent", nil)
        assert(root.Parent == nil and folder.Parent == root and inner.Parent == folder)
        nonmetadata:SetProperty("Parent", inner)
        assert(nonmetadata.Parent == invalid)
        local copy = root:Clone()
        assert(copy:FindFirstChild("Visible"):FindFirstChild("Nested") ~= inner)
        copy:SetProperty("Parent", part)
        assert(copy.Parent == part)
        root:SetProperty("Parent", part)
        assert(root.Parent == part)
        copy:Destroy()
    end
    print("ADORNMENT_METADATA_OK")
    """ };
scene.Scripts.Add(script);
var logs = new List<string>();
new LuaXRuntime(scene, output: logs.Add).Run(script.Id);
if (!logs.SequenceEqual(["ADORNMENT_METADATA_OK", $"{script.Name} finished."]))
    throw new Exception(string.Join(Environment.NewLine, logs));
var restored = JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(scene, GameProjectStore.JsonOptions), GameProjectStore.JsonOptions)!;
GameProjectStore.EnsureProject(restored);
var part = restored.Workspace.Children.Single(node => node.Name == "AdornmentMetadataPart");
foreach (var className in new[] {"SelectionBox","SelectionSphere","ForceField"})
{
    var root = part.Children.Single(node => node.Type == className);
    var folder = root.Children.Single(node => node.Name == "Visible");
    if (folder.Type != "Folder" || folder.Children.Single().Name != "Nested" || folder.Children.Single().Type != "Folder")
        throw new Exception("Metadata folder did not persist correctly.");
}
Console.WriteLine("Adornment folder metadata passed.");

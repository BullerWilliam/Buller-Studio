using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
Run(scene, """
    local function named(class, name, parent)
        local item = Instance.new(class, parent)
        item:SetProperty("Name", name)
        return item
    end
    local branch = named("Folder", "BranchProbe", workspace)
    local inner = named("Folder", "InnerProbe", branch)
    local leaf = named("Part", "LeafProbe", inner)
    local other = named("Folder", "OtherProbe", workspace)
    assert(workspace:GetFullName() == "Workspace" and leaf:GetFullName() == "Workspace.BranchProbe.InnerProbe.LeafProbe")
    assert(leaf:IsDescendantOf(game) and game:IsAncestorOf(leaf) and workspace:IsDescendantOf(game))
    assert(not leaf:IsDescendantOf({Id=branch.Id}) and not leaf:IsDescendantOf(branch.Id) and not game:IsAncestorOf({Id=leaf.Id}))
    assert(leaf:IsDescendantOf(branch) and not leaf:IsDescendantOf(leaf))
    local actualGame = game
    game = {}
    assert(leaf:IsDescendantOf(actualGame) and not leaf:IsDescendantOf(game))
    game = actualGame
    assert(workspace:IsAncestorOf(leaf) and branch:IsAncestorOf(leaf) and inner:IsAncestorOf(leaf))
    assert(not leaf:IsAncestorOf(branch) and not branch:IsAncestorOf(branch) and not other:IsAncestorOf(leaf))
    assert(not branch:IsAncestorOf(nil) and not branch:IsAncestorOf({Id=leaf.Id}))
    assert(branch:FindFirstDescendant("LeafProbe") == leaf and branch:FindFirstDescendant("InnerProbe") == inner)
    assert(branch:FindFirstDescendant("BranchProbe") == nil and branch:FindFirstDescendant(leaf.Id) == nil)
    assert(branch:FindFirstDescendant("leafprobe") == nil and branch:FindFirstDescendant("Absent") == nil)
    inner:SetProperty("Parent", nil)
    assert(not leaf:IsDescendantOf(game) and not game:IsAncestorOf(leaf) and leaf:GetFullName() == "InnerProbe.LeafProbe")
    assert(leaf:IsDescendantOf(inner))
    assert(not branch:IsAncestorOf(leaf) and inner:IsAncestorOf(leaf) and branch:FindFirstDescendant("LeafProbe") == nil)
    inner:SetProperty("Parent", other)
    assert(leaf:IsDescendantOf(game) and game:IsAncestorOf(leaf) and leaf:GetFullName() == "Workspace.OtherProbe.InnerProbe.LeafProbe")
    assert(inner:FindFirstChild("LeafProbe") == leaf and inner:FindFirstChild(leaf.Id) == nil)
    assert(other:FindFirstChild("LeafProbe") == nil and other:FindFirstChild("LeafProbe", true) == leaf)
    assert(other:FindFirstChildWhichIsA("BasePart", true) == leaf and other:FindFirstChildWhichIsA("BasePart", false) == nil)
    assert(inner:FindFirstChildOfClass("Part") == leaf and inner:FindFirstChildOfClass("BasePart") == nil)
    assert(inner:FindFirstChild({Id=inner.Id}, "LeafProbe") == nil)
    assert(other:FindFirstChildWhichIsA("BasePart", 1) == nil)
    inner.Name = "PendingInnerName"
    assert(leaf:FindFirstAncestor("PendingInnerName") == inner and leaf:FindFirstAncestor("InnerProbe") == nil)
    inner:SetProperty("Name", "InnerProbe")
    leaf.Name = "PendingLeafName"
    assert(leaf:GetFullName() == "Workspace.OtherProbe.InnerProbe.PendingLeafName")
    assert(other:FindFirstDescendant("PendingLeafName") == leaf and other:FindFirstDescendant("LeafProbe") == nil)
    assert(inner:FindFirstChild("PendingLeafName") == leaf and inner:FindFirstChild("LeafProbe") == nil)
    leaf:SetProperty("Name", "LeafProbe")
    assert(other:IsAncestorOf(leaf) and other:FindFirstDescendant("LeafProbe") == leaf)
    local copy = other:Clone()
    copy:SetProperty("Name", "CopyProbe")
    copy:SetProperty("Parent", workspace)
    local copiedLeaf = copy:FindFirstDescendant("LeafProbe")
    assert(copiedLeaf and copiedLeaf ~= leaf and copy:IsAncestorOf(copiedLeaf) and not copy:IsAncestorOf(leaf))
    print("INSTANCE_HIERARCHY_OK")
    """, "INSTANCE_HIERARCHY_OK");
var restored = JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(scene, GameProjectStore.JsonOptions), GameProjectStore.JsonOptions)
    ?? throw new Exception("Hierarchy did not deserialize.");
GameProjectStore.EnsureProject(restored);
Run(restored, """
    local other = assert(workspace:FindFirstChild("OtherProbe"))
    local copy = assert(workspace:FindFirstChild("CopyProbe"))
    local leaf = assert(other:FindFirstDescendant("LeafProbe"))
    local copiedLeaf = assert(copy:FindFirstDescendant("LeafProbe"))
    assert(leaf ~= copiedLeaf and not copy:IsAncestorOf(leaf) and copy:IsAncestorOf(copiedLeaf))
    assert(workspace:IsAncestorOf(leaf) and other:IsAncestorOf(leaf))
    leaf:Destroy()
    assert(other:FindFirstDescendant("LeafProbe") == nil and not other:IsAncestorOf(leaf))
    assert(copy:FindFirstDescendant("LeafProbe") == copiedLeaf)
    print("INSTANCE_HIERARCHY_RELOAD_OK")
    """, "INSTANCE_HIERARCHY_RELOAD_OK");

static void Run(GameProject scene, string source, string sentinel)
{
    scene.Scripts.Clear();
    var script = new GameScript { Source = source };
    scene.Scripts.Add(script);
    var logs = new List<string>();
    new LuaXRuntime(scene, output: logs.Add).Run(script.Id);
    if (!logs.SequenceEqual([sentinel, $"{script.Name} finished."]))
        throw new Exception($"Expected {sentinel}:" + Environment.NewLine + string.Join(Environment.NewLine, logs));
}

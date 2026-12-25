using System.IO;
using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var part0 = new SceneNode { Type = "Part", Name = "Part0", Position = [0, 0, 0] };
var part1 = new SceneNode { Type = "Part", Name = "Part1", Position = [2, 0, 0] };
scene.Workspace.Children.AddRange([part0, part1]);
var script = new GameScript { Source = """
    local a, b = workspace.Part0, workspace.Part1
    local weld = Instance.new("ManualWeld", a);assert(weld:IsA("ManualWeld") and weld:IsA("ManualSurfaceJointInstance") and weld:IsA("JointInstance"))
    weld.Part0, weld.Part1 = a, b
    weld.C0 = CFrame.new(1, 2, 3)
    weld.C1 = CFrame.new(-1, 0, 2)
    print("MANUAL_WELD_OK")
    """ };
scene.Scripts.Add(script); var output = new List<string>(); var runtime = new LuaXRuntime(scene, output: output.Add); runtime.Run(script.Id);
for (var i = 0; i < 40; i++) runtime.Update(.05f);
if (!output.Contains("MANUAL_WELD_OK")) throw new Exception(string.Join(" | ", output));
var weld = part0.Children.Single(n => n.Type == "ManualWeld");
if (weld.Part0 != part0.Id || weld.Part1 != part1.Id) throw new Exception("ManualWeld endpoints did not persist.");
var clone = GameProjectStore.CloneSubtree(weld, out _)!; if (clone.Type != "ManualWeld" || clone.Part1 != part1.Id) throw new Exception("ManualWeld clone lost joint references.");
var path = Path.Combine(Path.GetTempPath(), "buller-manual-weld-" + Guid.NewGuid().ToString("N")); scene.ProjectPath = path;
try { await GameProjectStore.SaveAsync(scene); var loaded = await GameProjectStore.LoadAsync(path); var loadedWeld = loaded.Workspace.Children.Single(n => n.Name == "Part0").Children.Single(n => n.Type == "ManualWeld"); if (loadedWeld.Part1 != part1.Id) throw new Exception("ManualWeld disk reload lost references."); }
finally { if (Directory.Exists(path)) Directory.Delete(path, true); }
Console.WriteLine("ManualWeld lifecycle smoke passed.");

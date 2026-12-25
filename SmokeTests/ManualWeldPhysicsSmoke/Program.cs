using System.IO;
using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var driver = new SceneNode { Type = "Part", Name = "Driver", Position = [0, 0, 0], Size = [2, 2, 2], Anchored = true };
var follower = new SceneNode { Type = "Part", Name = "Follower", Position = [2, 0, 0], Size = [2, 2, 2], Anchored = false };
var weld = new SceneNode { Type = "ManualWeld", Name = "LegacyWeld", Part0 = driver.Id, Part1 = follower.Id, Part0OffsetPosition = [0, 0, 0], Part1OffsetPosition = [0, 0, 0], Part0OffsetRotation = [0, 0, 0], Part1OffsetRotation = [0, 0, 0] };
driver.Children.Add(weld); scene.Workspace.Children.AddRange([driver, follower]);
var logs = new List<string>();
var runtime = new LuaXRuntime(scene, output: logs.Add);
var script = new GameScript { Source = """
    local w = workspace.Driver.LegacyWeld
    assert(w:IsA("ManualWeld") and w:IsA("ManualSurfaceJointInstance") and w:IsA("JointInstance"))
    w.C0 = CFrame.new(1, 2, 3)
    w.C1 = CFrame.new(-1, 0, 2)
    local c0, c1 = w:GetProperty("C0"), w:GetProperty("C1")
    assert(c0.Position.X == 1 and c0.Position.Y == 2 and c0.Position.Z == 3)
    assert(c1.Position.X == -1 and c1.Position.Y == 0 and c1.Position.Z == 2)
    print("MANUAL_WELD_FRAMES_OK")
    """ };
scene.Scripts.Add(script); runtime.Run(script.Id); for (var i = 0; i < 10; i++) runtime.Update(.05f);
if (!logs.Contains("MANUAL_WELD_FRAMES_OK")) throw new Exception(string.Join(" | ", logs));
if (weld.Part0 != driver.Id || weld.Part1 != follower.Id || !weld.Part0OffsetPosition.SequenceEqual(new float[] { 1, 2, 3 }) || !weld.Part1OffsetPosition.SequenceEqual(new float[] { -1, 0, 2 })) throw new Exception("ManualWeld script values did not sync to the model.");
var physics = new PhysicsSimulationService(scene, _ => { });
physics.Step(.05f);
driver.Position = [5, 0, 0]; physics.Step(.05f);
if (Math.Abs(follower.Position[0] - 7) > .01f || Math.Abs(follower.Position[1] - 2) > .01f || Math.Abs(follower.Position[2] - 1) > .01f) throw new Exception($"ManualWeld follower misaligned: [{string.Join(",", follower.Position)}]");
var clone = GameProjectStore.CloneSubtree(driver, out _)!; var cloneWeld = clone.Children.Single(n => n.Type == "ManualWeld"); if (cloneWeld.Part0 != clone.Id || cloneWeld.Part1 != follower.Id) throw new Exception("ManualWeld clone endpoint remap was incorrect.");
runtime.DestroyFromPhysics(follower);
if (weld.Part1.Length != 0) throw new Exception("Destroying endpoint did not clear ManualWeld.Part1.");
var path = Path.Combine(Path.GetTempPath(), "buller-manual-weld-physics-" + Guid.NewGuid().ToString("N")); scene.ProjectPath = path;
try { await GameProjectStore.SaveAsync(scene); var loaded = await GameProjectStore.LoadAsync(path); var loadedWeld = loaded.Workspace.Children.Single(n => n.Name == "Driver").Children.Single(n => n.Type == "ManualWeld"); if (loadedWeld.Part1.Length != 0) throw new Exception("ManualWeld reload retained destroyed endpoint."); }
finally { if (Directory.Exists(path)) Directory.Delete(path, true); }
Console.WriteLine("ManualWeld physics smoke passed.");

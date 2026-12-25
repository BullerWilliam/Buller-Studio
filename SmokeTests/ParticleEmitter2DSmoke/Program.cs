using BullerStudio.Models;
using BullerStudio.Services;
using System.Text.Json;
using System.IO;

static SceneNode Make(string type, string name) => new() { Type = type, Name = name };
var project = new GameProject();
var player = Make("Player", "LocalPlayer");
var playerGui = Make("PlayerGui", "PlayerGui");
var screen = Make("ScreenGui", "ScreenGui");
var frame = Make("Frame", "Frame");
var emitter = new SceneNode { Type = "ParticleEmitter2D", Name = "Emitter", Rate = 2, TimeScale = 1, SpeedRange = [-10, -10], LifetimeRange = [10, 10], SizeSequence = [new(0, 2), new(1, 10)], TransparencySequence = [new(0, 0), new(1, 1)] };
var auto = new SceneNode { Type = "ParticleEmitter2D", Name = "Auto", Rate = 4, TimeScale = 1, SpeedRange = [-10, -10], LifetimeRange = [10, 10] };
frame.Children.Add(emitter); frame.Children.Add(auto); screen.Children.Add(frame); playerGui.Children.Add(screen); player.Children.Add(playerGui); project.Players.Children.Add(player);
var malformed = new SceneNode { Type="ParticleEmitter2D", Name="Malformed", SizeSequence=[new(0,200000),new(1,1)], TransparencySequence=null!, Angle=-90 };
frame.Children.Add(malformed);
GameProjectStore.EnsureProject(project);
if(malformed.SizeSequence[0].Value!=4 || malformed.TransparencySequence[0].Value!=0 || malformed.Angle!=-90)throw new Exception("malformed normalization or signed angle");
if (emitter.SpeedRange[0] != -10 || auto.SpeedRange[0] != -10) throw new Exception("negative speed normalization");
project.Scripts.Add(new GameScript { Source = """
local f=game.Players.LocalPlayer.PlayerGui.ScreenGui.Frame
local e=f.Emitter
assert(e:IsA("ParticleEmitter2D") and e:IsA("Instance"),"constructor hierarchy")
local made=Instance.new("ParticleEmitter2D",f)
assert(made:IsA("ParticleEmitter2D") and made.Parent==f,"constructor parent")
e.Enabled=false
e.Acceleration=Vector2.new(0,20)
e.EmissionOffset=Vector2.new(4,-10)
e.EmissionAngle=0
e:Emit(1)
assert(e.Enabled==false and e.Rate==2,"typed properties")
assert(not pcall(function() e:FastForward() end),"FastForward requires exactly one frame count")
assert(not pcall(function() e.Rate=1e9 end) and e.Rate==2,"invalid setter atomic")
print("PARTICLE_EMITTER_2D_RUNTIME_OK")
""" });
var logs = new List<string>();
var runtime = new LuaXRuntime(project, output: logs.Add);
runtime.Run(project.Scripts[0].Id);
if (emitter.Rate != 2 || !logs.Contains("PARTICLE_EMITTER_2D_RUNTIME_OK")) throw new Exception(string.Join("\n", logs));
var initial = runtime.SnapshotParticleEmitter2DForTests(emitter.Id);
if (initial.Count != 1 || initial[0].VX != -10 || initial[0].X != 4 || initial[0].Y != -10) throw new Exception("Emit(1) snapshot");
project.Scripts.Clear(); project.Scripts.Add(new GameScript { Source = "local e=game.Players.LocalPlayer.PlayerGui.ScreenGui.Frame.Emitter; e:FastForward(30)" }); runtime.Run(project.Scripts[0].Id);
var half = runtime.SnapshotParticleEmitter2DForTests(emitter.Id);
if (half.Count != 1 || Math.Abs(half[0].Age - .5) > 1e-8 || Math.Abs(half[0].X + 1) > 1e-8 || Math.Abs(half[0].Y + 7.5) > 1e-8 || half[0].VX >= 0) throw new Exception("disabled motion");
project.Scripts.Clear(); project.Scripts.Add(new GameScript { Source = "local a=game.Players.LocalPlayer.PlayerGui.ScreenGui.Frame.Auto; a:Clear()" }); runtime.Run(project.Scripts[0].Id); for (var i = 0; i < 4; i++) runtime.Update(.25f);
var autoSnapshot = runtime.SnapshotParticleEmitter2DForTests(auto.Id);
if (autoSnapshot.Count != 4 || autoSnapshot.Any(p => p.VX >= 0)) throw new Exception("untouched automatic emission");
project.Scripts.Clear(); project.Scripts.Add(new GameScript { Source = "local e=game.Players.LocalPlayer.PlayerGui.ScreenGui.Frame.Emitter; e:Clear()" });
runtime.Run(project.Scripts[0].Id);
if (runtime.SnapshotParticleEmitter2DForTests(emitter.Id).Count != 0) throw new Exception("clear");
project.Scripts.Clear(); project.Scripts.Add(new GameScript { Source = "local e=game.Players.LocalPlayer.PlayerGui.ScreenGui.Frame.Emitter; e.Enabled=false; e:Emit(1); e:FastForward(30)" });
runtime.Run(project.Scripts[0].Id);
if (runtime.SnapshotParticleEmitter2DForTests(emitter.Id).Count != 1) throw new Exception("disabled existing particle");
project.Scripts.Clear(); project.Scripts.Add(new GameScript { Source = "local e=game.Players.LocalPlayer.PlayerGui.ScreenGui.Frame.Emitter; e:FastForward(600)" });
runtime.Run(project.Scripts[0].Id);
if (runtime.SnapshotParticleEmitter2DForTests(emitter.Id).Count != 0) throw new Exception("expiry");
var json = JsonSerializer.Serialize(project, GameProjectStore.JsonOptions);
var roundTrip = JsonSerializer.Deserialize<GameProject>(json, GameProjectStore.JsonOptions)!; GameProjectStore.EnsureProject(roundTrip);
var persisted = GameProjectStore.Flatten(roundTrip.Players.Children).First(n => n.Type == "ParticleEmitter2D" && n.Name == "Emitter");
if (persisted.SpeedRange[0] != -10) throw new Exception("reload negative speed");
var folder = Path.Combine(Path.GetTempPath(), "buller-particle-smoke-" + Guid.NewGuid().ToString("N")); project.ProjectPath = folder; GameProjectStore.SaveAsync(project).GetAwaiter().GetResult();
var loaded = GameProjectStore.LoadAsync(folder).GetAwaiter().GetResult(); var loadedEmitter = GameProjectStore.Flatten(loaded.Players.Children).First(n => n.Type == "ParticleEmitter2D" && n.Name == "Emitter");
if (loadedEmitter.SpeedRange[0] != -10 || loadedEmitter.Angle != 0) throw new Exception("disk negative speed or zero angle");
loaded.Scripts.Add(new GameScript { Source = "local e=game.Players.LocalPlayer.PlayerGui.ScreenGui.Frame.Emitter; assert(e.Speed.Min==-10); print(\"PARTICLE_EMITTER_2D_RELOAD_OK\")" });
var reloadLogs = new List<string>(); new LuaXRuntime(loaded, output: reloadLogs.Add).Run(loaded.Scripts[^1].Id); if (!reloadLogs.Contains("PARTICLE_EMITTER_2D_RELOAD_OK")) throw new Exception("runtime reload");
Directory.Delete(folder, true); Console.WriteLine("PARTICLE_EMITTER_2D_RUNTIME_OK");

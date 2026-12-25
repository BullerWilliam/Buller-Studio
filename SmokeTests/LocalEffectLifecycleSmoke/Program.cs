using System.IO;
using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var part = new SceneNode { Type = "Part", Name = "EmitterPart" };
var fire = new SceneNode { Type = "Fire", Name = "Fire" };
var smoke = new SceneNode { Type = "Smoke", Name = "Smoke" };
var sparkles = new SceneNode { Type = "Sparkles", Name = "Sparkles" };
part.Children.AddRange([fire, smoke, sparkles]);
scene.Workspace.Children.Add(part);
var script = new GameScript { Source = """
    local part = workspace.EmitterPart
    local fire, smoke, sparkles = part.Fire, part.Smoke, part.Sparkles
    fire.Size = 8
    fire.Heat = 12
    fire.SecondaryColor = Color3.fromRGB(20, 40, 60)
    smoke.Size = 4
    smoke.RiseVelocity = 6
    smoke.Opacity = .7
    sparkles.SparkleColor = Color3.fromRGB(200, 100, 50)
    print("LOCAL_EFFECT_AUTHORING_OK")
    """ };
scene.Scripts.Add(script);
var output = new List<string>();
var runtime = new LuaXRuntime(scene, output: output.Add);
runtime.Run(script.Id);
for (var i = 0; i < 40; i++) runtime.Update(.05f);
if (!output.Contains("LOCAL_EFFECT_AUTHORING_OK")) throw new Exception(string.Join(" | ", output));
if (fire.EffectSize != 8 || fire.Heat != 12 || fire.SecondaryColor != "#14283C" || smoke.EffectSize != 4 || smoke.RiseVelocity != 6 || Math.Abs(smoke.Opacity - .7f) > .001 || sparkles.Color != "#C86432") throw new Exception("Effect writes did not synchronize to the model.");
var clone = GameProjectStore.CloneSubtree(part, out _)!;
var cloneFire = clone.Children.Single(n => n.Name == "Fire");
if (cloneFire.EffectSize != 8 || cloneFire.Heat != 12 || clone.Children.Single(n => n.Name == "Sparkles").Color != "#C86432") throw new Exception("Effect clone lost authored fields.");
var folder=Path.Combine(Path.GetTempPath(),"buller-effects-"+Guid.NewGuid().ToString("N"));scene.ProjectPath=folder;
try {
 await GameProjectStore.SaveAsync(scene);var loaded=await GameProjectStore.LoadAsync(folder);
 var loadedPart = loaded.Workspace.Children.Single(n => n.Name == "EmitterPart");
 if (loadedPart.Children.Single(n => n.Name == "Smoke").RiseVelocity != 6 || loadedPart.Children.Single(n => n.Name == "Fire").Heat != 12 || loadedPart.Children.Single(n=>n.Name=="Sparkles").Color!="#C86432")throw new Exception("Effect disk load lost authored fields.");
} finally {if(Directory.Exists(folder))Directory.Delete(folder,true);}
Console.WriteLine("Local effect lifecycle smoke passed.");

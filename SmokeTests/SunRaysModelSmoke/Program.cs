using BullerStudio.Models;
using BullerStudio.Services;
using System.Text.Json;

void Check(bool valid, string message) { if (!valid) throw new Exception(message); }
var source = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "../../../../../Services/LuaXRuntime.cs"));
Check(source.Contains("\"ColorCorrectionEffect\", \"SunRaysEffect\""), "SunRaysEffect not creatable");
var sun = new SceneNode { Type = "SunRaysEffect", SunRaysIntensity = .3f, SunRaysSpread = .6f, Enabled = false };
Check(SceneNodeTypes.IsPostEffectClass(sun) && InstanceClassHierarchy.IsA(sun, "PostEffect") && !SceneNodeTypes.IsPostEffect(sun), "PostEffect classification failed");
var copy = JsonSerializer.Deserialize<SceneNode>(JsonSerializer.Serialize(sun))!;
Check(copy.Type == sun.Type && copy.SunRaysIntensity == .3f && copy.SunRaysSpread == .6f && !copy.Enabled, "SunRaysEffect JSON roundtrip failed");
Console.WriteLine("SunRaysEffect model passed.");

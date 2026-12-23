using BullerStudio.Models;
using BullerStudio.Services;
using System.Text.Json;

void Check(bool valid, string message) { if (!valid) throw new Exception(message); }
var source = File.ReadAllText(args.Length == 0 ? Path.Combine(AppContext.BaseDirectory, "../../../../../Services/LuaXRuntime.cs") : args[0]);
Check(source.Contains("\"CanvasGroup\", \"UICanvasGroup\""), "Canonical CanvasGroup not creatable");
var group = new SceneNode { Type = "CanvasGroup", GroupTransparency = .4f, GroupColor3 = "#123456", ClipsDescendants = false };
Check(group.ClipsDescendants && InstanceClassHierarchy.IsA(group, "GuiObject") && InstanceClassHierarchy.IsA(group, "GuiBase2d"), "CanvasGroup clipping or inheritance failed");
var copy = JsonSerializer.Deserialize<SceneNode>(JsonSerializer.Serialize(group))!;
Check(copy.Type == "CanvasGroup" && copy.ClipsDescendants && copy.GroupColor3 == "#123456" && copy.GroupTransparency == .4f, "CanvasGroup data roundtrip failed");
var legacy = new SceneNode { Type = "UICanvasGroup", ClipsDescendants = false };
Check(!legacy.ClipsDescendants && InstanceClassHierarchy.IsA(legacy, "GuiObject"), "Legacy behavior changed");
Console.WriteLine("CanvasGroup model passed.");

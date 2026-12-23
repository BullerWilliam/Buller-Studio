using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
scene.Workspace.Children.Add(new SceneNode { Type = "Sound", Name = "SeedSound", Asset = "seed.wav" });
var driver = new GameScript { Source = """
    local sound = workspace.SeedSound
    assert(sound.SoundId == "seed.wav" and sound.Asset == "seed.wav")
    local changes = 0
    sound:GetPropertyChangedSignal("SoundId"):Connect(function() changes = changes + 1 end)
    local child = Instance.new("Folder", sound)
    child:SetProperty("Name", "SoundId")
    assert(sound:FindFirstChild("SoundId") == child and sound.SoundId == "seed.wav")
    sound.SoundId = "rbxassetid://12345"
    assert(sound.Asset == "rbxassetid://12345" and changes == 1)
    sound.SoundId = "rbxassetid://12345"
    assert(changes == 1)
    sound.Asset = "audio/local.wav"
    assert(sound.SoundId == "audio/local.wav" and changes == 2)
    sound:SetProperty("SoundId", "next.wav")
    assert(sound:GetProperty("SoundId") == "next.wav" and sound.Asset == "next.wav" and changes == 3)
    sound.SoundId = 123
    assert(sound.SoundId == "next.wav" and changes == 3)
    local clone = sound:Clone()
    assert(clone.SoundId == "next.wav")
    print("SOUND_ID_OK")
    """ };
scene.Scripts.Add(driver);
var logs = new List<string>();
var runtime = new LuaXRuntime(scene, output: logs.Add);
runtime.Run(driver.Id);
if (!logs.Contains("SOUND_ID_OK")) throw new Exception(string.Join("\n", logs));
var restored = JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(scene, GameProjectStore.JsonOptions), GameProjectStore.JsonOptions)!;
GameProjectStore.EnsureProject(restored);
if (restored.Workspace.Children.Single(n => n.Name == "SeedSound").Asset != "next.wav") throw new Exception("SoundId persistence failed.");
Console.WriteLine("SoundId alias passed.");

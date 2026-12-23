using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var driver = new GameScript { Source = """
    local sound = Instance.new("Sound", workspace)
    local function verify(playing)
        assert(sound.IsPlaying == playing)
        assert(sound.isPlaying == playing)
        assert(sound.IsPaused == not playing)
        assert(sound:GetProperty("IsPlaying") == playing)
        assert(sound:GetProperty("IsPaused") == not playing)
    end
    verify(false)
    local child = Instance.new("Folder", sound)
    child:SetProperty("Name", "IsPlaying")
    assert(sound:FindFirstChild("IsPlaying") == child)
    local playingChild = Instance.new("Folder", sound)
    playingChild:SetProperty("Name", "Playing")
    assert(sound:FindFirstChild("Playing") == playingChild)
    assert(sound.Playing == false)
    verify(false)
    sound:Play()
    verify(true)
    sound:Pause()
    verify(false)
    sound:Resume()
    verify(true)
    sound:Stop()
    verify(false)
    sound.Playing = true
    verify(true)
    sound.Playing = false
    verify(false)
    sound:SetProperty("Playing", true)
    verify(true)
    assert(not pcall(function() sound.IsPlaying = false end))
    assert(not pcall(function() sound:SetProperty("IsPaused", true) end))
    verify(true)
    sound:Stop()
    verify(false)
    print("SOUND_PLAYBACK_STATE_OK")
    """ };
scene.Scripts.Add(driver);
var logs = new List<string>();
var runtime = new LuaXRuntime(scene, output: logs.Add);
runtime.Run(driver.Id);
if (!logs.Contains("SOUND_PLAYBACK_STATE_OK")) throw new Exception(string.Join("\n", logs));
Console.WriteLine("Sound playback state smoke passed.");

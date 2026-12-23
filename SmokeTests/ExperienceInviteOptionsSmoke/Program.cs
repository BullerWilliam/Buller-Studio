using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
Run(scene, """
    local t = Instance.new("ExperienceInviteOptions", game.ReplicatedStorage)
    assert(t and t.Parent == game.ReplicatedStorage, "create and parent invite options")
    assert(t:IsA("ExperienceInviteOptions") and t:IsA("Instance"))
    assert(t.InviteUser == 0 and t.InviteMessageId == "" and t.PromptMessage == "" and t.LaunchData == "")
    local changed, property = 0, 0
    t.Changed:Connect(function(name) if name == "PromptMessage" then changed = changed + 1 end end)
    t:GetPropertyChangedSignal("PromptMessage"):Connect(function() property = property + 1 end)
    t.PromptMessage = "Come join me!"
    t.PromptMessage = "Come join me!"
    assert(t.PromptMessage == "Come join me!")
    t:SetProperty("InviteUser", 1234567890)
    t.InviteMessageId = "rbxassetid://12345"
    t.LaunchData = string.rep("a", 200)
    assert(t:GetProperty("InviteUser")==1234567890 and t.InviteMessageId=="rbxassetid://12345" and #t.LaunchData==200)
    assert(not pcall(function() t.InviteUser = 1.5 end))
    assert(not pcall(function() t.InviteUser = "123" end))
    assert(not pcall(function() t.PromptMessage = false end))
    assert(not pcall(function() t.LaunchData = string.rep("b", 201) end))
    assert(t.InviteUser==1234567890 and t.PromptMessage=="Come join me!" and #t.LaunchData==200)
    assert(changed==1 and property==1, "exactly once change signals")
    local clone=t:Clone()
    assert(clone.InviteUser==t.InviteUser and clone.InviteMessageId==t.InviteMessageId and clone.LaunchData==t.LaunchData)
    clone.PromptMessage = "clone"
    assert(t.PromptMessage=="Come join me!" and clone.PromptMessage=="clone")
    clone.Name = "ClonedInviteOptions"
    clone.Parent = game.ReplicatedStorage
    print("EXPERIENCE_INVITE_OPTIONS_OK")
    """, "EXPERIENCE_INVITE_OPTIONS_OK");
var restored = JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(scene, GameProjectStore.JsonOptions), GameProjectStore.JsonOptions)!;
GameProjectStore.EnsureProject(restored);
Run(restored, """
    local t=game.ReplicatedStorage.ExperienceInviteOptions
    local clone=game.ReplicatedStorage.ClonedInviteOptions
    assert(t.PromptMessage=="Come join me!" and clone.PromptMessage=="clone")
    assert(t.InviteUser==1234567890 and t.InviteMessageId=="rbxassetid://12345" and #t.LaunchData==200)
    clone.LaunchData=""
    assert(#t.LaunchData==200 and clone.LaunchData=="")
    print("EXPERIENCE_INVITE_OPTIONS_RELOAD_OK")
    """, "EXPERIENCE_INVITE_OPTIONS_RELOAD_OK");

static void Run(GameProject scene, string source, string sentinel)
{
    scene.Scripts.Clear();
    var script = new GameScript { Source = source };
    scene.Scripts.Add(script);
    var logs = new List<string>();
    new LuaXRuntime(scene, output: logs.Add).Run(script.Id);
    if (!logs.SequenceEqual([sentinel, $"{script.Name} finished."]))
        throw new Exception(string.Join(Environment.NewLine, logs));
    Console.WriteLine(sentinel);
}

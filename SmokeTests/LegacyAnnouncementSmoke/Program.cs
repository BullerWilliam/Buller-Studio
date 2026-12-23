using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
Run(scene, """
    local message=Instance.new("Message", workspace)
    local hint=Instance.new("Hint", workspace)
    assert(message and hint and message.Parent==workspace and hint.Parent==workspace, "create and parent announcements")
    assert(message:IsA("Message") and hint:IsA("Hint") and hint:IsA("Message") and not message:IsA("Hint"))
    assert(message.Text=="" and hint.Text=="")
    local changed, signal=0,0
    message.Changed:Connect(function(name) if name=="Text" then changed=changed+1 end end)
    message:GetPropertyChangedSignal("Text"):Connect(function() signal=signal+1 end)
    message.Text="Welcome!"
    message.Text="Welcome!"
    hint:SetProperty("Text","Find the key.")
    assert(message:GetProperty("Text")=="Welcome!" and hint.Text=="Find the key." and changed==1 and signal==1)
    assert(not pcall(function() message.Text=123 end))
    assert(message.Text=="Welcome!")
    local cloned=hint:Clone()
    assert(cloned.Text==hint.Text)
    cloned.Name="StoredHint"; cloned.Parent=game.ReplicatedStorage
    cloned.Text="Template"
    assert(hint.Text=="Find the key.")
    print("LEGACY_ANNOUNCEMENT_OK")
    """, "LEGACY_ANNOUNCEMENT_OK");
var global = LegacyAnnouncementService.GetPresentation(scene.Workspace, null);
if (global != ("Welcome!", "Find the key.")) throw new Exception("Global announcement presentation was wrong.");
var localGui = new SceneNode { Type = "PlayerGui", Children = [
    new SceneNode { Type = "Message", LegacyAnnouncementText = "Local" },
    new SceneNode { Type = "Hint", LegacyAnnouncementText = "" }
] };
var personal = LegacyAnnouncementService.GetPresentation(scene.Workspace, localGui);
if (personal != ("Local", "Find the key.")) throw new Exception("Local announcement selection was wrong.");
var restored = JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(scene, GameProjectStore.JsonOptions), GameProjectStore.JsonOptions)!;
GameProjectStore.EnsureProject(restored);
Run(restored, """
    assert(workspace.Message.Text=="Welcome!" and workspace.Hint.Text=="Find the key.")
    assert(game.ReplicatedStorage.StoredHint.Text=="Template")
    workspace.Hint.Text=""
    workspace.Message:Destroy()
    assert(workspace:FindFirstChild("Message")==nil)
    print("LEGACY_ANNOUNCEMENT_RELOAD_OK")
    """, "LEGACY_ANNOUNCEMENT_RELOAD_OK");
if (LegacyAnnouncementService.GetPresentation(restored.Workspace, null) != ("", ""))
    throw new Exception("Cleared and destroyed announcements should not display.");
var localPlayer = new SceneNode { Type = "Player", Name = "LocalPlayer", Children = [
    new SceneNode { Type = "PlayerGui", Name = "PlayerGui" }
] };
restored.Players.Children.Add(localPlayer);
Run(restored, """
    local gui=game.Players.LocalPlayer.PlayerGui
    local h=Instance.new("Hint", gui)
    assert(h and h.Parent==gui)
    h.Text="Private hint"
    local g=Instance.new("Message", game.StarterGui)
    assert(g and g.Parent==game.StarterGui)
    g.Text="Template message"
    print("LEGACY_ANNOUNCEMENT_LOCAL_OK")
    """, "LEGACY_ANNOUNCEMENT_LOCAL_OK");
if (LegacyAnnouncementService.GetPresentation(restored.Workspace, localPlayer.Children.Single()) != ("", "Private hint"))
    throw new Exception("Local runtime announcement should not display a StarterGui template.");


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

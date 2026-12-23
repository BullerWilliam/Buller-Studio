using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var lua = new GameScript { Source = """
    local gui = Instance.new("ScreenGui", game.Gui)
    local group = Instance.new("CanvasGroup", gui)
    assert(group.ClassName == "CanvasGroup" and group:IsA("GuiObject"))
    assert(group.ClipsDescendants == true)
    assert(group:GetProperty("GroupTransparency") == 0)
    group:SetProperty("GroupTransparency", 0.4)
    group:SetProperty("GroupColor3", Color3.fromRGB(18,52,86))
    assert(math.abs(group:GetProperty("GroupTransparency")-0.4) < 0.001)
    assert(group:GetProperty("GroupColor3") == Color3.fromRGB(18,52,86))
    group:SetProperty("ClipsDescendants", false)
    assert(group:GetProperty("ClipsDescendants") == true)
    local copy = group:Clone()
    assert(copy.ClassName == "CanvasGroup" and copy:GetProperty("GroupColor3") == group:GetProperty("GroupColor3"))
    local legacy = Instance.new("UICanvasGroup", gui)
    assert(legacy.ClassName == "UICanvasGroup")
    print("CANVAS_GROUP_OK")
    """ };
scene.Scripts.Add(lua);
var logs = new List<string>();
new LuaXRuntime(scene, output: logs.Add).Run(lua.Id);
if (!logs.SequenceEqual(["CANVAS_GROUP_OK", $"{lua.Name} finished."])) throw new Exception(string.Join(Environment.NewLine, logs));

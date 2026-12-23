using BullerStudio.Models;
using BullerStudio.Services;
using System.Text.Json;

var scene = new GameProject();
scene.Gui.Children.Single().Children.Add(new SceneNode { Type = "TextLabel", Name = "SeedLabel", TextColor = "#123456" });
scene.Gui.Children.Single().Children.Add(new SceneNode { Type = "TextLabel", Name = "InvalidLabel", TextColor = "invalid" });
var driver = new GameScript { Source = """
    local function rgb(c,r,g,b)
        return typeof(c) == "Color3" and math.abs(c.R-r/255)<0.00001 and math.abs(c.G-g/255)<0.00001 and math.abs(c.B-b/255)<0.00001
    end
    local screen = game.Gui.ScreenGui
    local seed = screen.SeedLabel
    assert(rgb(seed.TextColor3,18,52,86))
    assert(screen.InvalidLabel.TextColor == "invalid" and rgb(screen.InvalidLabel.TextColor3,255,255,255))
    for _, name in ipairs({"TextLabel","TextButton","TextBox"}) do
        local node = Instance.new(name, screen)
        node:SetProperty("Name", "Probe" .. name)
        local changes = 0
        node:GetPropertyChangedSignal("TextColor3"):Connect(function() changes = changes + 1 end)
        local child = Instance.new("Folder", node)
        child:SetProperty("Name", "TextColor3")
        assert(node:FindFirstChild("TextColor3") == child)
        node.TextColor3 = Color3.fromRGB(32,64,96)
        assert(node.TextColor == "#204060" and rgb(node.TextColor3,32,64,96) and changes == 1)
        node.TextColor3 = Color3.fromRGB(32,64,96)
        node.TextColor3 = "invalid"
        assert(changes == 1)
        node.TextColor = "#102030"
        assert(rgb(node.TextColor3,16,32,48) and changes == 2)
        node:SetProperty("TextColor3", Color3.fromRGB(1,2,3))
        assert(rgb(node:GetProperty("TextColor3"),1,2,3) and changes == 3)
        assert(rgb(node:Clone().TextColor3,1,2,3))
        node.TextColor = "#AA0000"
        assert(changes == 4)
        local legacyChanges = 0
        node:GetPropertyChangedSignal("TextColor"):Connect(function() legacyChanges = legacyChanges + 1 end)
        node.TextColor = "#aa0000"
        assert(changes == 4 and legacyChanges == 1 and node.TextColor == "#aa0000")
        node.TextColor3 = Color3.fromRGB(170,0,0)
        assert(changes == 4 and legacyChanges == 1 and node.TextColor == "#aa0000")
        node.TextColor = "Red"
        assert(changes == 5 and legacyChanges == 2)
        node.TextColor = "#FF0000"
        assert(changes == 5 and legacyChanges == 3)
        node.TextColor3 = Color3.fromRGB(255,0,0)
        assert(changes == 5 and legacyChanges == 3)
        node.TextColor3 = Color3.fromRGB(1,2,3)
        assert(changes == 6 and legacyChanges == 4)
    end
    print("TEXT_COLOR3_OK")
    """ };
scene.Scripts.Add(driver);
var logs = new List<string>();
var runtime = new LuaXRuntime(scene, output: logs.Add);
runtime.Run(driver.Id);
if (!logs.Contains("TEXT_COLOR3_OK")) throw new Exception(string.Join("\n",logs));
var restored = JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(scene,GameProjectStore.JsonOptions),GameProjectStore.JsonOptions)!;
GameProjectStore.EnsureProject(restored);
foreach (var name in new[] {"TextLabel","TextButton","TextBox"})
    if (restored.Gui.Children.Single().Children.Single(n => n.Name == "Probe"+name).TextColor != "#010203") throw new Exception("Text color persistence failed.");
Console.WriteLine("TextColor3 smoke passed.");

using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var project = new GameProject();
var lua = new GameScript
{
    Source = """
        local value = Instance.new("BrickColorValue", workspace)
        assert(value:IsA("ValueBase") and value.Value.Number == 194)
        assert(BrickColor.palette(0).Number == 141 and BrickColor.palette(127).Number == 1003)
        assert(not pcall(function() BrickColor.palette(128) end))
        assert(BrickColor.new("Bright red").Color:ToHex() == "c4281c")
        assert(BrickColor.new(Color3.fromRGB(255, 0, 191)).Number == 1032)
        assert(BrickColor.new(1, 0, 0).Number == 1004)
        assert(BrickColor.new("invalid").Number == 194)
        local hits, propertyHits, callbackNumber = 0, 0, 0
        value.Changed:Connect(function(actual)
            hits = hits + 1
            assert(typeof(actual) == "BrickColor", "Changed receives a typed BrickColor")
            callbackNumber = actual.Number
        end)
        value:GetPropertyChangedSignal("Value"):Connect(function(...)
            assert(select("#", ...) == 0, "property signal takes no arguments")
            propertyHits = propertyHits + 1
        end)
        value.Value = BrickColor.new("Hot pink")
        assert(hits == 1 and propertyHits == 1 and callbackNumber == 1032, "direct write and signals")
        value.Value = BrickColor.palette(54)
        value:SetProperty("Value", BrickColor.new(1032))
        pcall(function() value.Value = Color3.new(0, 0, 0) end)
        pcall(function() value.Value = nil end)
        pcall(function() value:SetProperty("Value", 1032) end)
        pcall(function() value:SetProperty("Value", nil) end)
        assert(value.Value == BrickColor.new(1032) and hits == 1 and propertyHits == 1, "equal and invalid writes preserve value")
        local firstGold = BrickColor.new("Gold")
        local secondGold = BrickColor.palette(70)
        assert(firstGold.Name == secondGold.Name and firstGold.Number == 127 and secondGold.Number == 333, "same name distinct palette IDs")
        assert(firstGold ~= secondGold and BrickColor.new(333) == secondGold, "identity is by number")
        assert(firstGold.Color:ToHex() == "dcbc81" and secondGold.Color:ToHex() == "efb838", "same-name colors keep separate RGB")
        value:SetProperty("Value", secondGold)
        assert(value.Value == secondGold and hits == 2 and propertyHits == 2 and callbackNumber == 333, "explicit write parity")
        local other = Instance.new("BrickColorValue", workspace)
        other.Value = firstGold
        print("BRICK_COLOR_VALUE_OK")
        """
};
project.Scripts.Add(lua);
var logs = new List<string>();
new LuaXRuntime(project, output: logs.Add).Run(lua.Id);
if (!logs.Any(line => line == "BRICK_COLOR_VALUE_OK") || logs.Any(line => line.Contains("assertion failed", StringComparison.OrdinalIgnoreCase)))
    throw new Exception(string.Join(Environment.NewLine, logs));
var json = JsonSerializer.Serialize(project, GameProjectStore.JsonOptions);
var restored = JsonSerializer.Deserialize<GameProject>(json, GameProjectStore.JsonOptions)!;
GameProjectStore.EnsureProject(restored);
var storedColors = restored.Workspace.Children.Where(node => node.Type == "BrickColorValue")
    .Select(node => node.BrickColorNumber).Order().ToArray();
if (!storedColors.SequenceEqual(new int[] { 127, 333 }))
    throw new Exception("BrickColorValue did not retain both distinct Gold IDs after save/reload.");
Console.WriteLine("BrickColorValue passed.");

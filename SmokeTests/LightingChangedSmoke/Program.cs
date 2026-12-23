using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var lua = new GameScript { Source = """
local l = game:GetService("Lighting")
local s = l:FindFirstChildOfClass("Sky")
assert(typeof(l.LightingChanged) == "RBXScriptSignal", "LightingChanged signal missing")
local events = {}
local con = l.LightingChanged:Connect(function(flag, ...)
    assert(type(flag) == "boolean" and select("#", ...) == 0)
    table.insert(events, flag and "sky" or "light")
end)
local function expect(count, kind)
    task.wait()
    assert(#events == count, "count " .. #events .. " expected " .. count)
    if kind then assert(events[count] == kind) end
end
l.ClockTime = 6
expect(1, "light")
l.TimeOfDay = "06:00"
expect(1)
l:SetMinutesAfterMidnight(420)
expect(2, "light")
l.Brightness = 3
expect(3, "light")
l:SetProperty("Brightness", 3)
expect(3)
l.Ambient = Color3.fromRGB(20,40,60)
expect(4, "light")
l.FogStart = 20
l.FogEnd = 200
l.FogColor = Color3.new(0,0,0)
l.GlobalShadows = false
expect(4)
s.SkyboxFt = "rbxassetid://500"
expect(5, "sky")
s.SkyboxFt = "rbxassetid://500"
expect(5)
s.Parent = nil
expect(6, "sky")
s.SkyboxFt = "rbxassetid://501"
expect(6)
s.Parent = l
expect(7, "sky")
s:Destroy()
expect(8, "sky")
s = Instance.new("Sky", l)
expect(9, "sky")
local a = Instance.new("Atmosphere", l)
expect(9)
a.Density = .75
expect(10, "light")
a:SetProperty("Haze", 2)
expect(11, "light")
a.Glare = 1
expect(12, "light")
a.Offset = .25
expect(13, "light")
a.Decay = Color3.fromRGB(9,8,7)
expect(14, "light")
a.Density = .75
expect(14)
a.Density = math.huge
expect(14)
assert(a.Density == .75)
a.Parent = nil
expect(14)
a.Density = .5
expect(14)
con:Disconnect()
l.ClockTime = 8
expect(14)
print("LIGHTING_CHANGED_OK")
""" };
scene.Scripts.Add(lua);
var logs = new List<string>();
var runtime = new LuaXRuntime(scene, output: logs.Add);
runtime.Run(lua.Id);
for (var i = 0; i < 120; i++) runtime.Update(.05f);
if (!logs.Contains("LIGHTING_CHANGED_OK") || scene.Lighting.ClockTime != 8) throw new Exception(string.Join(Environment.NewLine, logs));

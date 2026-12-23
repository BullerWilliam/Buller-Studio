using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var lua = new GameScript { Source = """
    local light = game:GetService("Lighting")
    local sun = Instance.new("SunRaysEffect", light)
    assert(sun.ClassName == "SunRaysEffect" and sun:IsA("PostEffect"))
    sun:SetProperty("Intensity", 0.3)
    sun:SetProperty("Spread", 0.6)
    sun:SetProperty("Enabled", false)
    assert(math.abs(sun:GetProperty("Intensity")-0.3) < 0.001)
    assert(math.abs(sun:GetProperty("Spread")-0.6) < 0.001)
    assert(sun:GetProperty("Enabled") == false)
    sun:SetProperty("Spread", 2)
    assert(sun:GetProperty("Spread") == 1)
    local copy = sun:Clone()
    assert(copy.ClassName == "SunRaysEffect" and copy:GetProperty("Spread") == 1)
    print("SUN_RAYS_OK")
    """ };
scene.Scripts.Add(lua);
var logs = new List<string>();
new LuaXRuntime(scene, output: logs.Add).Run(lua.Id);
if (!logs.SequenceEqual(["SUN_RAYS_OK", $"{lua.Name} finished."])) throw new Exception(string.Join(Environment.NewLine, logs));

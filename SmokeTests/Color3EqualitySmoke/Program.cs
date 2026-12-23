using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var lua = new GameScript { Source = """
    local a = Color3.fromRGB(18,52,86)
    local b = Color3.new(18/255,52/255,86/255)
    local gui = Instance.new("ScreenGui", game.Gui)
    local group = Instance.new("CanvasGroup", gui)
    group:SetProperty("GroupColor3", a)
    local got = group:GetProperty("GroupColor3")
    local clone = group:Clone()
    print("COLOR_DIRECT_EQUAL", a == b)
    print("COLOR_PROPERTY_CHANNELS", got.R == a.R and got.G == a.G and got.B == a.B)
    print("COLOR_PROPERTY_EQUAL", got == a)
    print("COLOR_CLONE_EQUAL", clone:GetProperty("GroupColor3") == got)
    assert(typeof(a) == "Color3" and typeof(got) == "Color3")
    assert(a == b and not (a ~= b))
    assert(a ~= Color3.fromRGB(19,52,86) and a ~= Color3.fromRGB(18,53,86) and a ~= Color3.fromRGB(18,52,87))
    assert(a ~= { R=a.R,G=a.G,B=a.B } and { R=a.R,G=a.G,B=a.B } ~= a)
    assert(a ~= Vector3.new(a.R,a.G,a.B))
    assert(got == a and clone:GetProperty("GroupColor3") == got)
    print("COLOR3_EQUALITY_OK")
    """ };
scene.Scripts.Add(lua);
var logs = new List<string>();
new LuaXRuntime(scene, output: logs.Add).Run(lua.Id);
if (!logs.Contains("COLOR3_EQUALITY_OK")) throw new Exception(string.Join(Environment.NewLine, logs));

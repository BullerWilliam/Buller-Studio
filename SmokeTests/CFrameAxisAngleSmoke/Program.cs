using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

const string basis = """
    local function near(actual, expected)
        assert(math.abs(actual - expected) < 0.00001)
    end
    local function vector(v, x, y, z)
        near(v.X,x); near(v.Y,y); near(v.Z,z)
    end
    local function check(f)
        assert(typeof(f) == "CFrame")
        vector(f.RightVector,0,1,0)
        vector(f.UpVector,0,0,1)
        vector(f.LookVector,-1,0,0)
        vector(f.Position,0,0,0)
    end
    """;
var scene = new GameProject();
Run(scene, basis + "\n" + """
    local value = Instance.new("CFrameValue", workspace)
    value.Name = "AxisAngleFixtureValue"
    local count = 0
    value.Changed:Connect(function(...)
        assert(select("#",...) == 1)
        local payload = ...
        check(payload)
        count = count + 1
    end)
    value.Value = CFrame.fromAxisAngle(Vector3.new(1,1,1), 2*math.pi/3)
    check(value.Value)
    assert(count == 1)
    local function decomposition(expectedAngle, ex, ey, ez, ...)
        assert(select("#", ...) == 2)
        local axis, angle = ...
        assert(typeof(axis) == "Vector3" and type(angle) == "number")
        assert(math.abs(axis.X-ex)<1e-6 and math.abs(axis.Y-ey)<1e-6 and math.abs(axis.Z-ez)<1e-6)
        assert(math.abs(angle-expectedAngle)<1e-6)
    end
    local cyclic = CFrame.new(7,-11,13, 0,0,1, 1,0,0, 0,1,0)
    local diagonal = 1/math.sqrt(3)
    decomposition(2*math.pi/3, diagonal,diagonal,diagonal, cyclic:ToAxisAngle())
    decomposition(math.pi/2, 0,-1,0, CFrame.fromAxisAngle(Vector3.new(0,1,0),-math.pi/2):ToAxisAngle())
    decomposition(0, 1,0,0, CFrame.new(9,8,7):ToAxisAngle())
    assert(cyclic.ToAxisAngle({}) == nil)
    assert(CFrame.new(0,0,0, -1,0,0, 0,1,0, 0,0,1):ToAxisAngle() == nil)
    print("CFRAME_AXIS_ANGLE_WRITE_OK")
    """, "CFRAME_AXIS_ANGLE_WRITE_OK");
var json = JsonSerializer.Serialize(scene, GameProjectStore.JsonOptions);
var reloaded = JsonSerializer.Deserialize<GameProject>(json, GameProjectStore.JsonOptions)!;
GameProjectStore.EnsureProject(reloaded);
Run(reloaded, basis + "\n" + """
    local value = workspace:FindFirstChild("AxisAngleFixtureValue")
    assert(value and value:IsA("CFrameValue"))
    check(value.Value)
    print("CFRAME_AXIS_ANGLE_RELOAD_OK")
    """, "CFRAME_AXIS_ANGLE_RELOAD_OK");
Console.WriteLine("CFrame axis-angle Lua and persistence passed.");

static void Run(GameProject scene, string source, string sentinel)
{
    scene.Scripts.Clear();
    var lua = new GameScript { Source = source };
    scene.Scripts.Add(lua);
    var logs = new List<string>();
    new LuaXRuntime(scene, output: logs.Add).Run(lua.Id);
    if (!logs.SequenceEqual([sentinel, $"{lua.Name} finished."]))
        throw new Exception($"Expected {sentinel}; got:" + Environment.NewLine + string.Join(Environment.NewLine, logs));
}

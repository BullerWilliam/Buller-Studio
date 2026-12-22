using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
Run(scene, """
    local curve = Instance.new("RotationCurve", workspace)
    curve:SetProperty("Name", "RotationCurveFixture")
    local mode = Enum.KeyInterpolationMode
    local s = math.sqrt(3)/2
    local rotated = CFrame.new(7,-11,13, -0.5,-s,0, s,-0.5,0, 0,0,1)
    local function near(a,b) assert(math.abs(a-b) < 0.00001) end
    local function basis(f,x,y)
        assert(typeof(f)=="CFrame")
        near(f.RightVector.X,x); near(f.RightVector.Y,y); near(f.RightVector.Z,0)
        near(f.UpVector.X,-y); near(f.UpVector.Y,x); near(f.UpVector.Z,0)
        near(f.LookVector.X,0); near(f.LookVector.Y,0); near(f.LookVector.Z,-1)
        near(f.Position.X,0); near(f.Position.Y,0); near(f.Position.Z,0)
    end
    assert(curve.Length == 0)
    basis(curve:GetValueAtTime(1),1,0)
    local ending = RotationCurveKey.new(2,CFrame.identity,mode.Linear)
    assert(typeof(ending)=="RotationCurveKey")
    curve:InsertKey(ending)
    curve:InsertKey(RotationCurveKey.new(0,CFrame.identity,mode.Constant))
    local replacement = curve:InsertKey(RotationCurveKey.new(2,rotated,mode.Linear))
    assert(replacement[1] == false and replacement[2] == 2 and curve.Length == 2)
    local keys = curve:GetKeys()
    assert(keys[1].Time == 0 and keys[2].Time == 2)
    local fetched = curve:GetKeyAtIndex(2)
    fetched.Time = 4
    fetched.Value = CFrame.new(5,-3,8, 0,1,0, -1,0,0, 0,0,1)
    fetched.Interpolation = mode.Constant
    assert(fetched.Time == 4 and fetched.Interpolation == mode.Constant)
    basis(fetched.Value,0,-1)
    assert(keys[2].Time == 2 and keys[2].Interpolation == mode.Linear)
    basis(keys[2].Value,-0.5,s)
    assert(curve:GetKeyAtIndex(2).Time == 2 and curve.Length == 2)
    basis(curve:GetValueAtTime(2),-0.5,s)

    assert(not pcall(function() fetched.Time = 0/0 end))
    assert(not pcall(function() fetched.Value = Vector3.new(0,0,0) end))
    assert(not pcall(function() fetched.Value = CFrame.new(0,0,0, 2,0,0, 0,1,0, 0,0,1) end))
    assert(not pcall(function() fetched.Interpolation = "Constant" end))
    assert(fetched.Time == 4 and fetched.Interpolation == mode.Constant)
    basis(fetched.Value,0,-1)

    local added = curve:InsertKey(fetched)
    assert(added[1] == true and added[2] == 3 and curve.Length == 3)
    fetched.Time = 5
    fetched.Value = CFrame.identity
    assert(curve:GetKeyAtIndex(3).Time == 4)
    basis(curve:GetValueAtTime(4),0,-1)
    assert(curve:RemoveKeyAtIndex(3,1) == 1 and curve.Length == 2)
    basis(curve:GetValueAtTime(2),-0.5,s)
    basis(curve:GetValueAtTime(1),1,0)
    curve:InsertKey(RotationCurveKey.new(0,CFrame.identity,mode.Cubic))
    basis(curve:GetValueAtTime(0),1,0)
    local ok, failure = pcall(function() return curve:GetValueAtTime(1) end)
    assert(not ok and string.find(tostring(failure), "Cubic RotationCurve interpolation is not supported.", 1, true))
    curve:InsertKey(RotationCurveKey.new(0,CFrame.identity,mode.Linear))
    basis(curve:GetValueAtTime(1),0.5,s)
    local a, b = curve:GetKeyAtIndex(1), curve:GetKeyAtIndex(2)
    local function unchanged()
        assert(curve.Length == 2)
        assert(curve:GetKeyAtIndex(1).Time == 0 and curve:GetKeyAtIndex(2).Time == 2)
        basis(curve:GetValueAtTime(1),0.5,s)
    end
    assert(not pcall(function() curve:SetKeys({[2]=b}) end), "sparse keys accepted")
    unchanged()
    assert(not pcall(function() curve:SetKeys({a,b,extra=a}) end), "mixed keys accepted")
    unchanged()
    assert(not pcall(function() curve:SetKeys({["1"]=a,["2"]=b}) end), "string keys accepted")
    unchanged()
    assert(curve:SetKeys({b,a}) == 2, "valid dense keys rejected")
    unchanged()
    local tangentCurve = Instance.new("RotationCurve", workspace)
    local k = RotationCurveKey.new(0,CFrame.identity,mode.Linear)
    assert(k.LeftTangent == nil and k.RightTangent == nil)
    k.LeftTangent = -2.25
    assert(not pcall(function() k.RightTangent = 3.5 end))
    assert(k.LeftTangent == -2.25 and k.RightTangent == nil)
    k.Interpolation = mode.Cubic
    k.RightTangent = 3.5
    tangentCurve:InsertKey(k)
    local detached = tangentCurve:GetKeyAtIndex(1)
    assert(detached.LeftTangent == -2.25 and detached.RightTangent == 3.5)
    detached.Interpolation = mode.Constant
    assert(detached.LeftTangent == -2.25 and detached.RightTangent == nil)
    assert(tangentCurve:GetKeyAtIndex(1).RightTangent == 3.5)
    tangentCurve:InsertKey(detached)
    local stored = tangentCurve:GetKeyAtIndex(1)
    assert(stored.LeftTangent == -2.25 and stored.RightTangent == nil)
    print("ROTATION_CURVE_LUA_OK")
    """, "ROTATION_CURVE_LUA_OK");
var original = Find(scene);
var json = JsonSerializer.Serialize(scene, GameProjectStore.JsonOptions);
var raw = JsonSerializer.Deserialize<GameProject>(json, GameProjectStore.JsonOptions)!;
CheckRows(Find(raw));
var another = JsonSerializer.Deserialize<GameProject>(json, GameProjectStore.JsonOptions)!;
Find(another).RotationCurveKeys!.RemoveAt(0);
CheckRows(Find(raw));
CheckRows(original);
var clone = GameProjectStore.CloneSubtree(original, out _)!;
if (clone.Id == original.Id || ReferenceEquals(clone.RotationCurveKeys, original.RotationCurveKeys))
    throw new Exception("RotationCurve clone shares identity or rows.");
CheckRows(clone);
clone.RotationCurveKeys!.RemoveAt(0);
CheckRows(original);
GameProjectStore.EnsureProject(raw);
Run(raw, """
    local curve = assert(workspace:FindFirstChild("RotationCurveFixture"))
    local result = curve:GetValueAtTime(1)
    assert(typeof(result) == "CFrame")
    assert(math.abs(result.RightVector.X - 0.5) < 0.00001)
    assert(math.abs(result.RightVector.Y - math.sqrt(3)/2) < 0.00001)
    assert(result.Position.X == 0 and result.Position.Y == 0 and result.Position.Z == 0)
    print("ROTATION_CURVE_RELOAD_OK")
    """, "ROTATION_CURVE_RELOAD_OK");
Console.WriteLine("RotationCurve Lua and persistence passed.");

static SceneNode Find(GameProject scene) =>
    scene.Workspace.Children.Single(node => node.Name == "RotationCurveFixture" && node.Type == "RotationCurve");

static void CheckRows(SceneNode curve)
{
    var keys = curve.RotationCurveKeys;
    if (keys is not { Count: 2 } || keys[0].Time != 0 || keys[1].Time != 2)
        throw new Exception("Unexpected persisted key order.");
    var q = keys[1];
    double norm = Math.Sqrt(q.X*q.X + q.Y*q.Y + q.Z*q.Z + q.W*q.W);
    double dot = q.Z*Math.Sqrt(3)/2 + q.W/2;
    if (!(Math.Abs(norm - 1) < 0.00001 && Math.Abs(Math.Abs(dot) - 1) < 0.00001))
        throw new Exception("Persisted quaternion orientation or norm changed.");
}

static void Run(GameProject scene, string source, string sentinel)
{
    scene.Scripts.Clear();
    var script = new GameScript { Source = source };
    scene.Scripts.Add(script);
    var logs = new List<string>();
    new LuaXRuntime(scene, output: logs.Add).Run(script.Id);
    if (!logs.SequenceEqual([sentinel, $"{script.Name} finished."]))
        throw new Exception($"Expected {sentinel}:" + Environment.NewLine + string.Join(Environment.NewLine, logs));
}

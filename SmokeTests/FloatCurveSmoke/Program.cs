using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
var lua = new GameScript
{
    Source = """
        local curve = Instance.new("FloatCurve", workspace)
        assert(curve.Length == 0 and curve:GetValueAtTime(2) == nil, "empty curve policy")
        assert(not pcall(function() FloatCurveKey.new(0 / 0, 7) end), "non-finite key policy")
        assert(not pcall(function() FloatCurveKey.new(0, 7, Enum.KeyCode.Space) end), "typed interpolation enum")
        local a = FloatCurveKey.new(0, 0)
        local b = FloatCurveKey.new(2, 4, Enum.KeyInterpolationMode.Linear)
        assert(typeof(a) == "FloatCurveKey" and a.Interpolation == Enum.KeyInterpolationMode.Cubic)
        assert(a.LeftTangent == 0 and a.RightTangent == 0 and b.LeftTangent == 0 and b.RightTangent == 0, "default tangents are zero")
        a.RightTangent = 8
        b.LeftTangent = 0
        assert(not pcall(function() b.RightTangent = 2 end))
        local changedMode = FloatCurveKey.new(-5, 6)
        assert(changedMode.Interpolation == Enum.KeyInterpolationMode.Cubic, "default mode")
        changedMode.LeftTangent = -2
        changedMode.RightTangent = 9
        changedMode.Interpolation = Enum.KeyInterpolationMode.Constant
        assert(changedMode.LeftTangent == -2, "left tangent is preserved")
        changedMode.Interpolation = Enum.KeyInterpolationMode.Cubic
        assert(changedMode.RightTangent == 0, "changing to non-cubic discards the old right slope")
        assert(curve:SetKeys({b, a, FloatCurveKey.new(2, 99)}) == 2)
        assert(curve.Length == 2 and curve:GetValueAtTime(1) == 4 and curve:GetValueAtTime(2) == 4)
        local pair = curve:GetKeyIndicesAtTime(1)
        assert(pair[1] == 1 and pair[2] == 2)
        pair = curve:GetKeyIndicesAtTime(2)
        assert(pair[1] == 2 and pair[2] == 2, "exact key brackets itself")
        pair = curve:GetKeyIndicesAtTime(-10)
        assert(pair[1] == 1 and pair[2] == 1, "before first key")
        pair = curve:GetKeyIndicesAtTime(10)
        assert(pair[1] == 2 and pair[2] == 2, "after last key")
        assert(curve:GetValueAtTime(-10) == 0 and curve:GetValueAtTime(10) == 4, "hold endpoints policy")
        assert(curve:GetKeyAtIndex(0) == nil and curve:GetKeyAtIndex(3) == nil, "invalid index policy")
        local copy = curve:GetKeyAtIndex(2)
        copy.Value = 5
        a.Value = 100
        assert(curve:GetKeys()[1].Value == 0 and curve:GetValueAtTime(2) == 4)
        local allCopies = curve:GetKeys()
        allCopies[1].Value = 85
        assert(curve:GetKeyAtIndex(1).Value == 0, "GetKeys returns independent copies")
        assert(curve:GetKeyAtIndex(1).Interpolation == Enum.KeyInterpolationMode.Cubic, "retained key uses default mode")
        local changed = curve:InsertKey(copy)
        assert(changed[1] == false and changed[2] == 2 and curve:GetValueAtTime(2) == 5)
        assert(not pcall(function() curve:SetKeys({copy, {Time = 3, Value = 6}}) end))
        assert(curve.Length == 2 and curve:GetValueAtTime(2) == 5)
        changed = curve:InsertKey(FloatCurveKey.new(3, 7, Enum.KeyInterpolationMode.Constant))
        assert(changed[1] == true and changed[2] == 3 and curve:RemoveKeyAtIndex(3) == 1)
        curve.Length = 123
        assert(curve.Length == 2)
        local extra = Instance.new("FloatCurve")
        pair = extra:GetKeyIndicesAtTime(3)
        assert(pair[1] == 0 and pair[2] == 0, "empty brackets")
        local countChanges = 0
        extra:GetPropertyChangedSignal("Length"):Connect(function(...)
            assert(select("#", ...) == 0, "property signal takes no arguments")
            countChanges = countChanges + 1
        end)
        assert(extra:SetKeys({a, b}) == 2 and countChanges == 1, "SetKeys establishes count")
        assert(extra:SetKeys({b, a}) == 2 and countChanges == 1, "same count does not re-emit Length")
        assert(extra:SetKeys({}) == 0 and extra.Length == 0 and countChanges == 2, "SetKeys clears prior keys")
        assert(extra:RemoveKeyAtIndex(1) == 0 and countChanges == 2, "empty removal no-op")
        print("FLOAT_CURVE_OK")
        """
};
scene.Scripts.Add(lua);
var logs = new List<string>();
new LuaXRuntime(scene, output: logs.Add).Run(lua.Id);
if (!logs.Any(line => line == "FLOAT_CURVE_OK") || logs.Any(line => line.Contains("assertion failed", StringComparison.OrdinalIgnoreCase)))
    throw new Exception(string.Join(Environment.NewLine, logs));
var json = JsonSerializer.Serialize(scene, GameProjectStore.JsonOptions);
var restored = JsonSerializer.Deserialize<GameProject>(json, GameProjectStore.JsonOptions)!;
GameProjectStore.EnsureProject(restored);
var curve = restored.Workspace.Children.Single(item => item.Type == "FloatCurve");
if (curve.FloatCurveKeys is not { Count: 2 } keys || keys[0].RightTangent != 8 || keys[0].Interpolation != CurveInterpolation.Cubic
    || keys[1].Value != 5 || keys[1].Interpolation != CurveInterpolation.Linear)
    throw new Exception("FloatCurve data did not survive project serialization.");
curve.FloatCurveKeys = Enumerable.Repeat(new FloatCurveKeyData(2, 9, CurveInterpolation.Cubic),
    4096).Append(new FloatCurveKeyData(0, 10, CurveInterpolation.Linear)).ToList();
json = JsonSerializer.Serialize(restored, GameProjectStore.JsonOptions);
var oversized = JsonSerializer.Deserialize<GameProject>(json, GameProjectStore.JsonOptions)!;
GameProjectStore.EnsureProject(oversized);
if (oversized.Workspace.Children.Single(item => item.Type == "FloatCurve").FloatCurveKeys
    is not [{ Time: 2, Value: 9, Interpolation: CurveInterpolation.Cubic }])
    throw new Exception("Recovery must budget valid candidate rows before removing duplicates.");
Console.WriteLine("FloatCurve Lua and persistence passed.");

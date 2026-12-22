using BullerStudio.Services;

var expected = new Dictionary<string, (string[] Methods, string[] Properties)>
{
    ["FloatCurve"] = (["GetKeyAtIndex", "GetKeys", "GetKeyIndicesAtTime", "GetValueAtTime", "InsertKey", "RemoveKeyAtIndex", "SetKeys"], ["Length"]),
    ["RotationCurve"] = (["GetKeyAtIndex", "GetKeys", "GetKeyIndicesAtTime", "GetValueAtTime", "InsertKey", "RemoveKeyAtIndex", "SetKeys"], ["Length"]),
    ["MarkerCurve"] = (["GetMarkerAtIndex", "GetMarkers", "InsertMarkerAtTime", "RemoveMarkerAtIndex"], ["Length"]),
    ["Vector3Curve"] = (["X", "Y", "Z", "GetValueAtTime"], []),
    ["EulerRotationCurve"] = (["X", "Y", "Z", "GetAnglesAtTime", "GetRotationAtTime"], ["RotationOrder"]),
};
string[] generic = ["GetProperty", "Clone", "Destroy", "IsA"];
Check(expected.Keys, LuaXCurveCompletion.ClassNames, "class names");
foreach (var (type, entry) in expected)
{
    Check(entry.Methods.Concat(entry.Properties), LuaXCurveCompletion.GetMembers(type), type + " dot");
    Check(generic.Concat(entry.Methods), LuaXCurveCompletion.GetMethods(type, null, generic)!, type + " resolved colon");
    Check(generic.Concat(entry.Methods), LuaXCurveCompletion.GetMethods(null, type, generic)!, type + " inferred colon");
    Check(generic.Concat(entry.Methods), LuaXCurveCompletion.GetMethods(type, "Part", generic)!, type + " resolved priority");
    var copy = LuaXCurveCompletion.GetMembers(type);
    copy[0] = "Corrupt";
    Check(entry.Methods.Concat(entry.Properties), LuaXCurveCompletion.GetMembers(type), type + " independent result");
}
if (LuaXCurveCompletion.GetMembers("Part").Length != 0
    || LuaXCurveCompletion.GetMethods("Part", "FloatCurve", generic) is not null
    || LuaXCurveCompletion.GetMethods(null, null, generic) is not null
    || LuaXCurveCompletion.GetMethods(null, "floatcurve", generic) is not null)
    throw new Exception("Non-curve receiver must retain existing fallback.");
Console.WriteLine("Curve completion portable tests passed.");

static void Check(IEnumerable<string> expected, IEnumerable<string> actual, string context)
{
    if (!expected.SequenceEqual(actual))
        throw new Exception(context + ": expected " + string.Join(", ", expected) + "; got " + string.Join(", ", actual));
}

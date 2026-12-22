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
string[] cframeMethods = ["VectorToWorldSpace", "PointToWorldSpace", "VectorToObjectSpace", "PointToObjectSpace", "Inverse", "ToAxisAngle", "GetComponents", "ToWorldSpace", "ToObjectSpace"];
Check(["identity", "new", "fromAxisAngle", "fromMatrix"], LuaXCFrameCompletion.Constructors, "CFrame constructor");
Check(cframeMethods, LuaXCFrameCompletion.Methods, "CFrame colon");
Check(new[] { "Position", "X", "Y", "Z", "RightVector", "UpVector", "LookVector" }.Concat(cframeMethods), LuaXCFrameCompletion.Members, "CFrame dot");
foreach (var value in new[] { "CFrame.identity", "CFrame . new(1,2,3)", "CFrame.fromAxisAngle(Vector3.new(0,1,0), math.pi)", "CFrame.fromMatrix(v,x,y)", "CFrame.new(f(\")\"))" })
    if (LuaXCFrameCompletion.InferExpression(value) != "CFrame") throw new Exception("CFrame inference failed: " + value);
foreach (var value in new[] { "CFrame.Angles(1,2,3)", "CFrame.new().Position", "CFrame.new():PointToWorldSpace(v)", "CFrame.new(", "CFrame.identityX" })
    if (LuaXCFrameCompletion.InferExpression(value) is not null) throw new Exception("Incorrect CFrame inference: " + value);
if (LuaXCFrameCompletion.InferMember("CFrameConstructor", "identity") != "CFrame"
    || LuaXCFrameCompletion.InferMember("CFrameValue", "Value") != "CFrame"
    || LuaXCFrameCompletion.InferMember("CFrame", "Position") != "Vector3"
    || LuaXCFrameCompletion.InferMember("CFrame", "Y") != "number"
    || LuaXCFrameCompletion.InferMember("CFrame", "Rotation") is not null)
    throw new Exception("CFrame member type inference mismatch.");
Console.WriteLine("Curve and CFrame completion portable tests passed.");

static void Check(IEnumerable<string> expected, IEnumerable<string> actual, string context)
{
    if (!expected.SequenceEqual(actual))
        throw new Exception(context + ": expected " + string.Join(", ", expected) + "; got " + string.Join(", ", actual));
}

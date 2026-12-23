using BullerStudio.Services;

var expected = new Dictionary<string, (string[] Methods, string[] Properties)>
{
    ["FloatCurve"] = (["GetKeyAtIndex", "GetKeys", "GetKeyIndicesAtTime", "GetValueAtTime", "InsertKey", "RemoveKeyAtIndex", "SetKeys"], ["Length"]),
    ["RotationCurve"] = (["GetKeyAtIndex", "GetKeys", "GetKeyIndicesAtTime", "GetValueAtTime", "InsertKey", "RemoveKeyAtIndex", "SetKeys"], ["Length"]),
    ["MarkerCurve"] = (["GetMarkerAtIndex", "GetMarkers", "InsertMarkerAtTime", "RemoveMarkerAtIndex"], ["Length"]),
    ["CompositeValueCurve"] = (["GetComponentCurves", "GetValueAtTime"], ["CurveType"]),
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
string[] cframeMethods = ["VectorToWorldSpace", "PointToWorldSpace", "VectorToObjectSpace", "PointToObjectSpace", "Inverse", "ToAxisAngle", "ToEulerAngles", "ToEulerAnglesXYZ", "ToEulerAnglesYXZ", "ToOrientation", "AngleBetween", "GetComponents", "ToWorldSpace", "ToObjectSpace"];
Check(["identity", "new", "fromAxisAngle", "fromMatrix", "lookAt", "lookAlong", "fromEulerAngles", "fromEulerAnglesXYZ", "Angles", "fromEulerAnglesYXZ", "fromOrientation", "fromRotationBetweenVectors"], LuaXCFrameCompletion.Constructors, "CFrame constructor");
if (LuaXCFrameCompletion.InferExpression("CFrame.lookAt(p,q)") != "CFrame" || LuaXCFrameCompletion.InferExpression("CFrame.lookAlong(p,d,u)") != "CFrame") throw new Exception("look constructor inference failed.");
Check(cframeMethods, LuaXCFrameCompletion.Methods, "CFrame colon");
Check(new[] { "Position", "Rotation", "X", "Y", "Z", "RightVector", "UpVector", "LookVector", "XVector", "YVector", "ZVector" }.Concat(cframeMethods), LuaXCFrameCompletion.Members, "CFrame dot");
foreach (var value in new[] { "CFrame.fromRotationBetweenVectors(a,b)", "CFrame.Angles(1,2,3)", "CFrame.fromEulerAngles(1,2,3,Enum.RotationOrder.ZYX)", "CFrame.fromEulerAnglesXYZ(1,2,3)", "CFrame.fromEulerAnglesYXZ(1,2,3)", "CFrame.fromOrientation(1,2,3)", "CFrame.identity", "CFrame . new(1,2,3)", "CFrame.fromAxisAngle(Vector3.new(0,1,0), math.pi)", "CFrame.fromMatrix(v,x,y)", "CFrame.new(f(\")\"))" })
    if (LuaXCFrameCompletion.InferExpression(value) != "CFrame") throw new Exception("CFrame inference failed: " + value);
foreach (var value in new[] { "CFrame.AnglesX(1,2,3)", "CFrame.new().Position", "CFrame.new():PointToWorldSpace(v)", "CFrame.new(", "CFrame.identityX" })
    if (LuaXCFrameCompletion.InferExpression(value) is not null) throw new Exception("Incorrect CFrame inference: " + value);
if (LuaXCFrameCompletion.InferMember("CFrameConstructor", "identity") != "CFrame"
    || LuaXCFrameCompletion.InferMember("CFrameValue", "Value") != "CFrame"
    || LuaXCFrameCompletion.InferMember("CFrame", "Position") != "Vector3"
    || LuaXCFrameCompletion.InferMember("CFrame", "Y") != "number"
    || LuaXCFrameCompletion.InferMember("CFrame", "Rotation") != "CFrame"
    || LuaXCFrameCompletion.InferMember("CFrame", "ZVector") != "Vector3")
    throw new Exception("CFrame member type inference mismatch.");
Check(["new"], LuaXValueCompletion.GetMembers("RayConstructor")!, "Ray constructor");
Check(["Origin", "Direction", "Unit", "ClosestPoint", "Distance"], LuaXValueCompletion.GetMembers("Ray")!, "Ray members");
Check(["ClosestPoint", "Distance"], LuaXValueCompletion.GetMethods("Ray")!, "Ray methods");
Check(["new", "New", "palette", "random", "Random", "White", "Gray", "DarkGray", "Black", "Red", "Yellow", "Green", "Blue"], LuaXValueCompletion.GetMembers("BrickColorConstructor")!, "BrickColor constructor");
Check(["Name", "name", "Number", "number", "Color", "r", "g", "b"], LuaXValueCompletion.GetMembers("BrickColor")!, "BrickColor members");
Check([], LuaXValueCompletion.GetMethods("BrickColor")!, "BrickColor methods");
Check([], LuaXValueCompletion.GetMethods("RayConstructor")!, "Ray constructor methods");
if (LuaXValueCompletion.InferExpression("Ray.new(Vector3.zero, Vector3.one)") != "Ray"
    || LuaXValueCompletion.InferExpression("BrickColor.New(\"Bright red\")") != "BrickColor"
    || LuaXValueCompletion.InferExpression("BrickColor.random()") != "BrickColor"
    || LuaXValueCompletion.InferExpression("BrickColor.new(\"a)b\")") != "BrickColor"
    || LuaXValueCompletion.InferExpression("Ray.new(a,b).Unit") is not null
    || LuaXValueCompletion.InferExpression("Ray.new(a,b):ClosestPoint(p)") is not null
    || LuaXValueCompletion.InferExpression("Ray.fake()") is not null
    || LuaXValueCompletion.InferExpression("BrickColor.new(") is not null)
    throw new Exception("Ray/BrickColor constructor inference mismatch.");
if (LuaXValueCompletion.InferMember("RayValue", "Value") != "Ray"
    || LuaXValueCompletion.InferMember("BrickColorValue", "Value") != "BrickColor"
    || LuaXValueCompletion.InferMember("Ray", "Unit") != "Ray"
    || LuaXValueCompletion.InferMember("Ray", "Direction") != "Vector3"
    || LuaXValueCompletion.InferMember("BrickColor", "Color") != "Color3"
    || LuaXValueCompletion.InferMember("BrickColor", "Number") != "number"
    || LuaXValueCompletion.GetMembers("Part") is not null
    || LuaXValueCompletion.GetMethods("Part") is not null)
    throw new Exception("Ray/BrickColor member inference mismatch.");
Console.WriteLine("Curve, CFrame, Ray and BrickColor completion portable tests passed.");

static void Check(IEnumerable<string> expected, IEnumerable<string> actual, string context)
{
    if (!expected.SequenceEqual(actual))
        throw new Exception(context + ": expected " + string.Join(", ", expected) + "; got " + string.Join(", ", actual));
}

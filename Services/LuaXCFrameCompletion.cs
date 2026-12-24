using System.Text.RegularExpressions;

namespace BullerStudio.Services;

internal static class LuaXCFrameCompletion
{
    internal static string[] Constructors => ["identity", "new", "fromAxisAngle", "fromMatrix", "lookAt", "lookAlong", "fromEulerAngles", "fromEulerAnglesXYZ", "Angles", "fromEulerAnglesYXZ", "fromOrientation", "fromRotationBetweenVectors"];
    internal static string[] Methods => ["VectorToWorldSpace", "PointToWorldSpace", "VectorToObjectSpace", "PointToObjectSpace", "Inverse", "Lerp", "Orthonormalize", "ToAxisAngle", "ToEulerAngles", "ToEulerAnglesXYZ", "ToEulerAnglesYXZ", "ToOrientation", "AngleBetween", "GetComponents", "FuzzyEq", "ToWorldSpace", "ToObjectSpace"];
    internal static string[] Members => ["Position", "Rotation", "X", "Y", "Z", "RightVector", "UpVector", "LookVector", "XVector", "YVector", "ZVector", .. Methods];

    internal static string? InferExpression(string expression)
    {
        if (Regex.IsMatch(expression, @"^CFrame\s*\.\s*identity\s*$", RegexOptions.CultureInvariant)) return "CFrame";
        var match = Regex.Match(expression, @"^CFrame\s*\.\s*(?:new|fromAxisAngle|fromMatrix|lookAt|lookAlong|fromEulerAngles|fromEulerAnglesXYZ|Angles|fromEulerAnglesYXZ|fromOrientation|fromRotationBetweenVectors)\s*\(", RegexOptions.CultureInvariant);
        if (!match.Success) return null;
        var depth = 1;
        char quote = '\0';
        for (var index = match.Length; index < expression.Length; index++)
        {
            var c = expression[index];
            if (quote != '\0')
            {
                if (c == '\\') index++;
                else if (c == quote) quote = '\0';
                continue;
            }
            if (c is '\'' or '"') quote = c;
            else if (c == '(') depth++;
            else if (c == ')' && --depth == 0) return string.IsNullOrWhiteSpace(expression[(index + 1)..]) ? "CFrame" : null;
        }
        return null;
    }

    internal static string? InferMember(string? type, string member) => (type, member) switch
    {
        ("CFrameConstructor", "identity") => "CFrame",
        ("CFrameValue", "Value") => "CFrame",
        ("CFrame", "Rotation") => "CFrame",
        ("CFrame", "Position" or "RightVector" or "UpVector" or "LookVector" or "XVector" or "YVector" or "ZVector") => "Vector3",
        ("CFrame", "X" or "Y" or "Z") => "number",
        _ => null
    };
}

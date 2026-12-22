using System.Text.RegularExpressions;

namespace BullerStudio.Services;

internal static class LuaXValueCompletion
{
    internal static string? ConstructorType(string receiver) => receiver switch
    {
        "Ray" => "RayConstructor",
        "BrickColor" => "BrickColorConstructor",
        _ => null
    };

    internal static string[]? GetMembers(string? type) => type switch
    {
        "RayConstructor" => ["new"],
        "BrickColorConstructor" => ["new", "New", "palette", "random", "Random", "White", "Gray", "DarkGray", "Black", "Red", "Yellow", "Green", "Blue"],
        "Ray" => ["Origin", "Direction", "Unit", "ClosestPoint", "Distance"],
        "BrickColor" => ["Name", "name", "Number", "number", "Color", "r", "g", "b"],
        _ => null
    };

    internal static string[]? GetMethods(string? type) => type switch
    {
        "Ray" => ["ClosestPoint", "Distance"],
        "RayConstructor" or "BrickColorConstructor" or "BrickColor" => [],
        _ => null
    };

    internal static string? InferExpression(string expression)
    {
        var match = Regex.Match(expression, @"^(?<kind>Ray|BrickColor)\s*\.\s*(?<method>[A-Za-z]+)\s*\(", RegexOptions.CultureInvariant);
        if (!match.Success) return null;
        var type = match.Groups["kind"].Value;
        if (!(GetMembers(ConstructorType(type))?.Contains(match.Groups["method"].Value) ?? false)) return null;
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
            else if (c == ')' && --depth == 0) return string.IsNullOrWhiteSpace(expression[(index + 1)..]) ? type : null;
        }
        return null;
    }

    internal static string? InferMember(string? type, string member) => (type, member) switch
    {
        ("RayValue", "Value") => "Ray",
        ("BrickColorValue", "Value") => "BrickColor",
        ("Ray", "Origin" or "Direction") => "Vector3",
        ("Ray", "Unit") => "Ray",
        ("BrickColor", "Name" or "name") => "string",
        ("BrickColor", "Number" or "number" or "r" or "g" or "b") => "number",
        ("BrickColor", "Color") => "Color3",
        _ => null
    };
}

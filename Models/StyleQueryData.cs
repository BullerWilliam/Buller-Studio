namespace BullerStudio.Models;

public sealed class StyleQueryData
{
    public Dictionary<string, SceneAttributeValue> Conditions { get; set; } = new(StringComparer.Ordinal);

    public void Normalize()
    {
        Conditions ??= new(StringComparer.Ordinal);
        foreach (var (name, value) in Conditions.ToArray())
        {
            var valid = value is not null && name switch
            {
                "MinSize" or "MaxSize" => value.Type == "Vector2" && value.Components is { Length: 2 } && value.Components.All(float.IsFinite),
                "AspectRatioRange" => value.Type == "NumberRange" && value.Components is { Length: 2 } && value.Components.All(float.IsFinite) && value.Components[0] <= value.Components[1],
                "PreferredInput" => value.Type == "String" && value.StringValue is "KeyboardAndMouse" or "Gamepad" or "Touch" or "MicroGamepad",
                "ViewportDisplaySize" => value.Type == "String" && value.StringValue is "Small" or "Medium" or "Large",
                "ReducedMotionEnabled" => value.Type == "Boolean",
                _ => false
            };
            if (!valid) Conditions.Remove(name);
        }
    }
}

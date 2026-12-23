namespace BullerStudio.Models;

public sealed class HapticEffectData
{
    public static readonly string[] Types = ["Custom", "UIHover", "UIClick", "UINotification", "GameplayExplosion", "GameplayCollision"];
    public string Type { get; set; } = "Custom";
    public bool Looped { get; set; }
    public float[] Position { get; set; } = [0, 0, 0];
    public float Radius { get; set; }
    public List<FloatCurveKeyData> Keys { get; set; } = [];
    public static bool ValidRadius(double value) => double.IsFinite(value) && value >= 0 && value <= float.MaxValue;
}

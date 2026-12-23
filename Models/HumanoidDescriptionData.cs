namespace BullerStudio.Models;

public sealed class HumanoidDescriptionData
{
    public static readonly string[] Assets = ["ClimbAnimation", "Face", "FallAnimation", "GraphicTShirt", "Head", "IdleAnimation", "JumpAnimation", "LeftArm", "LeftLeg", "MoodAnimation", "Pants", "RightArm", "RightLeg", "RunAnimation", "Shirt", "SwimAnimation", "Torso", "WalkAnimation"];
    public static readonly string[] Scales = ["BodyTypeScale", "DepthScale", "HeadScale", "HeightScale", "ProportionScale", "WidthScale"];
    public static readonly string[] Accessories = ["BackAccessory", "FaceAccessory", "FrontAccessory", "HairAccessory", "HatAccessory", "NeckAccessory", "ShouldersAccessory", "WaistAccessory"];
    public static readonly string[] Colors = ["HeadColor", "LeftArmColor", "LeftLegColor", "RightArmColor", "RightLegColor", "TorsoColor"];
    public static readonly string[] Booleans = ["StaticFacialAnimation", "UseAvatarSettings"];
    public static readonly string[] Properties = [.. Assets, .. Scales, .. Accessories, .. Colors, .. Booleans];
    public Dictionary<string, long> AssetValues { get; set; } = new();
    public Dictionary<string, float> ScaleValues { get; set; } = new();
    public Dictionary<string, string> AccessoryValues { get; set; } = new();
    public Dictionary<string, float[]> ColorValues { get; set; } = new();
    public Dictionary<string, bool> BooleanValues { get; set; } = new();
    public double GetNumber(string name) => Assets.Contains(name) ? (double)AssetValues.GetValueOrDefault(name) : ScaleValues.GetValueOrDefault(name, name is "BodyTypeScale" or "ProportionScale" ? 0f : 1f);
    public bool TrySetNumber(string name, double value)
    {
        if (!double.IsFinite(value) || value < 0) return false;
        if (Assets.Contains(name) && value <= 9007199254740991d && Math.Truncate(value) == value)
        { AssetValues[name] = (long)value; return true; }
        if (Scales.Contains(name) && value <= float.MaxValue)
        { ScaleValues[name] = (float)value; return true; }
        return false;
    }
    public string GetAccessory(string name) => AccessoryValues.GetValueOrDefault(name, string.Empty);
    public float[] GetColor(string name) => ColorValues.TryGetValue(name, out var value) && value is { Length: 3 } ? value : [1, 1, 1];
    public bool GetBoolean(string name) => BooleanValues.GetValueOrDefault(name);
}

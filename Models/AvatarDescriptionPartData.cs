namespace BullerStudio.Models;

public sealed class AvatarDescriptionPartData
{
    public static readonly string[] AccessoryTypes = ["Unknown", "Hat", "Hair", "Face", "Neck", "Shoulder", "Front", "Back", "Waist", "TShirt", "Shirt", "Pants", "Jacket", "Sweater", "Shorts", "LeftShoe", "RightShoe", "DressSkirt", "Eyebrow", "Eyelash"];
    public static readonly string[] MakeupTypes = ["Face", "Lip", "Eye"];
    public static readonly string[] BodyParts = ["Head", "Torso", "LeftArm", "RightArm", "LeftLeg", "RightLeg"];

    public long AssetId { get; set; }
    public string AccessoryType { get; set; } = "Unknown";
    public string BodyPart { get; set; } = "Head";
    public string MakeupType { get; set; } = "Face";
    public string HeadShape { get; set; } = string.Empty;
    public bool IsLayered { get; set; }
    public int Order { get; set; }
    public float Puffiness { get; set; }
    public float[] Position { get; set; } = [0, 0, 0];
    public float[] Rotation { get; set; } = [0, 0, 0];
    public float[] Scale { get; set; } = [1, 1, 1];
    public float[] Color { get; set; } = [1, 1, 1];

    public static bool IsDescription(SceneNode? node) => node?.Type is "AccessoryDescription" or "BodyPartDescription" or "MakeupDescription";
    public double GetNumber(string property) => property switch { "AssetId" => AssetId, "Order" => Order, _ => Puffiness };
    public bool TrySetNumber(string property, double value)
    {
        if (!double.IsFinite(value)) return false;
        switch (property)
        {
            case "AssetId" when value >= 0 && value <= 9007199254740991d && Math.Truncate(value) == value: AssetId = (long)value; return true;
            case "Order" when value >= int.MinValue && value <= int.MaxValue && Math.Truncate(value) == value: Order = (int)value; return true;
            case "Puffiness" when Math.Abs(value) <= float.MaxValue: Puffiness = (float)value; return true;
            default: return false;
        }
    }
}

namespace BullerStudio.Models;

public sealed class AnimationConstraintData
{
    public static readonly string[] NumericProperties = ["AngularDamping", "AngularStrength", "LinearDamping", "LinearStrength", "MaxForce", "MaxTorque"];
    public static readonly string[] Properties = [.. NumericProperties, "IsKinematic", "Transform", "Attachment0", "Attachment1", "C0", "C1", "Part0", "Part1", "Color", "Enabled", "Visible", "Active"];
    public float AngularDamping { get; set; } = 1;
    public float AngularStrength { get; set; } = 1;
    public float LinearDamping { get; set; } = 1;
    public float LinearStrength { get; set; } = 1;
    public float MaxForce { get; set; } = 100000;
    public float MaxTorque { get; set; } = 100000;
    public bool IsKinematic { get; set; } = true;
    public bool Visible { get; set; }
    public int BrickColorNumber { get; set; } = 194;
    public float[] Transform { get; set; } = SceneNode.IdentityCFrame();

    public float GetNumber(string name) => name switch
    {
        "AngularDamping" => AngularDamping, "AngularStrength" => AngularStrength, "LinearDamping" => LinearDamping,
        "LinearStrength" => LinearStrength, "MaxForce" => MaxForce, "MaxTorque" => MaxTorque, _ => 0
    };

    public bool TrySetNumber(string name, double value)
    {
        if (!double.IsFinite(value) || value < 0 || value > float.MaxValue) return false;
        switch (name)
        {
            case "AngularDamping": AngularDamping = (float)value; break;
            case "AngularStrength": AngularStrength = (float)value; break;
            case "LinearDamping": LinearDamping = (float)value; break;
            case "LinearStrength": LinearStrength = (float)value; break;
            case "MaxForce": MaxForce = (float)value; break;
            case "MaxTorque": MaxTorque = (float)value; break;
            default: return false;
        }
        return true;
    }
}

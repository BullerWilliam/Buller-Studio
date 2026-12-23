namespace BullerStudio.Models;

public sealed class FaceControlsData
{
    public static readonly string[] Names =
    [
        "ChinRaiser", "ChinRaiserUpperLip", "Corrugator", "EyesLookDown", "EyesLookLeft",
        "EyesLookRight", "EyesLookUp", "FlatPucker", "Funneler", "JawDrop",
        "JawLeft", "JawRight", "LeftBrowLowerer", "LeftCheekPuff", "LeftCheekRaiser",
        "LeftDimpler", "LeftEyeClosed", "LeftEyeUpperLidRaiser", "LeftInnerBrowRaiser", "LeftLipCornerDown",
        "LeftLipCornerPuller", "LeftLipStretcher", "LeftLowerLipDepressor", "LeftNoseWrinkler", "LeftOuterBrowRaiser",
        "LeftUpperLipRaiser", "LipPresser", "LipsTogether", "LowerLipSuck", "MouthLeft",
        "MouthRight", "Pucker", "RightBrowLowerer", "RightCheekPuff", "RightCheekRaiser",
        "RightDimpler", "RightEyeClosed", "RightEyeUpperLidRaiser", "RightInnerBrowRaiser", "RightLipCornerDown",
        "RightLipCornerPuller", "RightLipStretcher", "RightLowerLipDepressor", "RightNoseWrinkler", "RightOuterBrowRaiser",
        "RightUpperLipRaiser", "TongueDown", "TongueOut", "TongueUp", "UpperLipSuck"
    ];

    public Dictionary<string, float> Values { get; set; } = new(StringComparer.Ordinal);

    public static bool IsFaceControls(SceneNode? node) => node?.Type is "FaceControls" or "CustomFaceControls";

    public static string? CanonicalProperty(string name) =>
        Names.FirstOrDefault(candidate => candidate.Equals(name, StringComparison.OrdinalIgnoreCase));

    public static bool CanParent(SceneNode source, SceneNode parent) =>
        IsFaceControls(source) && parent.Type == "MeshPart" && source.Children.Count == 0
        && !parent.Children.Any(child => IsFaceControls(child) && child.Id != source.Id);

    public float Get(string name) => Values.TryGetValue(name, out var value) && float.IsFinite(value) ? Math.Clamp(value, 0, 1) : 0;

    public bool TrySet(string name, double value)
    {
        if (CanonicalProperty(name) is not { } property || !double.IsFinite(value)) return false;
        var normalized = (float)Math.Clamp(value, 0, 1);
        if (normalized == 0) Values.Remove(property);
        else Values[property] = normalized;
        return true;
    }
}

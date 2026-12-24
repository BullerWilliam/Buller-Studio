namespace BullerStudio.Models;

public sealed class InputActionLabelData
{
    public static readonly string[] Properties = ["InputAction", "ResolvedText", "ResolvedImageContent", "FontFace", "ImageColor3", "ImageTransparency", "TextColor3", "TextSize", "TextTransparency", "TextWrapped", "TextXAlignment", "TextYAlignment"];
    public static readonly string[] XAlignments = ["Left", "Center", "Right"];
    public static readonly string[] YAlignments = ["Top", "Center", "Bottom"];
    public LocalFontFaceData FontFace { get; set; } = new();
    public float[] ImageColor { get; set; } = [1, 1, 1];
    public float[] TextColor { get; set; } = [0, 0, 0];
    public float ImageTransparency { get; set; }
    public float TextTransparency { get; set; }
    public float TextSize { get; set; } = 14;
    public bool TextWrapped { get; set; }
    public string TextXAlignment { get; set; } = "Center";
    public string TextYAlignment { get; set; } = "Center";
}

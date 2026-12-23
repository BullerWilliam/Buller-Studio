namespace BullerStudio.Models;

public sealed class TextBoundsParametersData
{
    public string Text { get; set; } = string.Empty;
    public bool RichText { get; set; }
    public float Size { get; set; } = 14;
    public float Width { get; set; }
    public LocalFontFaceData Font { get; set; } = new();

    public static bool ValidDimension(string property, double value) => double.IsFinite(value) && value <= float.MaxValue
        && (property == "Size" ? value > 0 && (float)value > 0 : property == "Width" && value >= 0);
}

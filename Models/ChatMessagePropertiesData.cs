namespace BullerStudio.Models;

public sealed record LocalFontFaceData
{
    public static readonly string[] Weights = ["Thin", "ExtraLight", "Light", "Regular", "Medium", "SemiBold", "Bold", "ExtraBold", "Heavy"];
    public static readonly string[] Styles = ["Normal", "Italic"];
    public string Family { get; init; } = "rbxasset://fonts/families/SourceSansPro.json";
    public string Weight { get; init; } = "Regular";
    public string Style { get; init; } = "Normal";
    public static bool IsFamilyValid(string value) => value.Length > 0 && value.Length <= 2048 && !value.Any(char.IsControl);
}

public sealed class ChatMessagePropertiesData
{
    public string Text { get; set; } = string.Empty;
    public string PrefixText { get; set; } = string.Empty;
    public string Translation { get; set; } = string.Empty;
    public float[] BackgroundColor { get; set; } = [1, 1, 1];
    public float[] TextColor { get; set; } = [0, 0, 0];
    public double BackgroundTransparency { get; set; }
    public bool TailVisible { get; set; } = true;
    public long TextSize { get; set; } = 16;
    public LocalFontFaceData FontFace { get; set; } = new();
    public static bool ValidTextSize(double value) => double.IsFinite(value) && value >= 1 && value <= 9007199254740991d && Math.Truncate(value) == value;
}

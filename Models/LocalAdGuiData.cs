namespace BullerStudio.Models;

/// <summary>Local authoring fields for AdGui only; does not fetch ads or report ad-serving status.</summary>
public sealed class LocalAdGuiData
{
    public string AdShape { get; set; } = "HorizontalRectangle";
    public bool EnableVideoAds { get; set; }
    public string FallbackImage { get; set; } = string.Empty;

    public void Normalize()
    {
        if (AdShape != "HorizontalRectangle") AdShape = "HorizontalRectangle";
        FallbackImage ??= string.Empty;
    }
}

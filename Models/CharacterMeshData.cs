using System.Globalization;

namespace BullerStudio.Models;

public sealed class CharacterMeshData
{
    public static readonly string[] IdProperties = ["MeshId", "BaseTextureId", "OverlayTextureId"];
    public static readonly string[] ContentProperties = ["MeshContent", "BaseTextureContent", "OverlayTextureContent"];
    public static readonly string[] Properties = ["BodyPart", .. IdProperties, .. ContentProperties];
    public string BodyPart { get; set; } = "Head";
    public string MeshUri { get; set; } = string.Empty;
    public string BaseTextureUri { get; set; } = string.Empty;
    public string OverlayTextureUri { get; set; } = string.Empty;

    public static bool IsAssetId(double value) => double.IsFinite(value) && value >= 0 && value <= 9007199254740991d && Math.Truncate(value) == value;
    public static string AssetUri(long id) => id == 0 ? string.Empty : "rbxassetid://" + id.ToString(CultureInfo.InvariantCulture);
    public static long AssetId(string uri) => uri.StartsWith("rbxassetid://", StringComparison.OrdinalIgnoreCase) && long.TryParse(uri.AsSpan(13), NumberStyles.None, CultureInfo.InvariantCulture, out long id) && IsAssetId(id) ? id : 0L;
    public static bool IsUri(string uri) => uri.Length <= 8192 && !uri.Any(char.IsControl) && (uri.Length == 0 || Uri.TryCreate(uri, UriKind.Absolute, out _));

    public string GetUri(string name) => name switch
    {
        "MeshId" or "MeshContent" => MeshUri,
        "BaseTextureId" or "BaseTextureContent" => BaseTextureUri,
        "OverlayTextureId" or "OverlayTextureContent" => OverlayTextureUri,
        _ => string.Empty
    };
    public void SetUri(string name, string uri)
    {
        switch (name)
        {
            case "MeshId" or "MeshContent": MeshUri = uri; break;
            case "BaseTextureId" or "BaseTextureContent": BaseTextureUri = uri; break;
            case "OverlayTextureId" or "OverlayTextureContent": OverlayTextureUri = uri; break;
        }
    }
}

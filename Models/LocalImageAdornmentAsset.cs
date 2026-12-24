namespace BullerStudio.Models;

public static class LocalImageAdornmentAsset
{
    public const string DefaultUri = "rbxasset://textures/SurfacesDefault.png";
    private const string Prefix = "rbxasset://";
    public static bool TryNormalize(string value,out string stored)
    {
        stored=string.Empty;
        if(value.Length>8192||value.Any(char.IsControl))return false;
        var path=value.Replace('\\','/');
        if(path.StartsWith(Prefix+"assets/",StringComparison.OrdinalIgnoreCase))path=path[Prefix.Length..];
        if(path.StartsWith("assets/",StringComparison.OrdinalIgnoreCase))
        {
            var pieces=path[7..].Split('/');
            if(pieces.Length==0||pieces.Any(piece=>piece.Length==0||piece is "." or ".."||piece.IndexOfAny([':', '<', '>', '|', '*', '?', '"', '#'])>=0))return false;
            stored="assets/"+string.Join('/',pieces);return true;
        }
        if(!CharacterMeshData.IsUri(value))return false;
        stored=value;return true;
    }
    public static string UriValue(string stored) => LocalPath(stored) is {} path ? Prefix+path : stored;
    public static string? LocalPath(string stored)
    {
        if(!TryNormalize(stored,out var normalized)||!normalized.StartsWith("assets/",StringComparison.Ordinal))return null;
        return normalized;
    }
}

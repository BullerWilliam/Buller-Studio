namespace BullerStudio.Services;

public static class EditorAssetAssignment
{
    public static bool IsImageAssetType(string type) => new[] { "png", "jpg", "jpeg", "bmp", "gif" }.Contains(type, StringComparer.OrdinalIgnoreCase);
    public static bool IsMeshAssetType(string type) => new[] { "obj", "gltf", "glb" }.Contains(type, StringComparer.OrdinalIgnoreCase);
    public static bool IsAudioAssetType(string type) => new[] { "wav", "mp3", "wma" }.Contains(type, StringComparer.OrdinalIgnoreCase);
    public static bool IsVideoAssetType(string type) => new[] { "mp4", "wmv", "avi", "mpeg", "mpg", "m4v", "mov", "webm" }.Contains(type, StringComparer.OrdinalIgnoreCase);

    public static string? ResolveProperty(string nodeType, string assetType, string? propertyOverride = null)
    {
        var image = IsImageAssetType(assetType);
        if (propertyOverride is not null)
        {
            if (!image) return null;
            if (nodeType == "ImageButton" && propertyOverride is "HoverImage" or "PressedImage") return propertyOverride;
            if (nodeType == "SurfaceAppearance" && propertyOverride is "ColorMap" or "NormalMap" or "RoughnessMap" or "MetalnessMap" or "EmissiveMaskContent") return propertyOverride;
            return null;
        }
        return nodeType switch
        {
            "Part" or "ParticleEmitter" or "Trail" when image => "Texture",
            "MeshPart" or "SpecialMesh" or "FileMesh" when IsMeshAssetType(assetType) => "MeshId",
            "MeshPart" or "SpecialMesh" or "FileMesh" when image => "TextureId",
            "UnionOperation" when IsMeshAssetType(assetType) => "Asset",
            "SurfaceAppearance" when image => "ColorMap",
            "ImageLabel" or "ImageButton" or "ImageHandleAdornment" when image => "Image",
            "Decal" or "Texture" when image => "Asset",
            "Sound" when IsAudioAssetType(assetType) => "Asset",
            "VideoFrame" when IsVideoAssetType(assetType) => "Video",
            _ => null
        };
    }
}

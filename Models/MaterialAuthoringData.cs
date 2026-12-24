namespace BullerStudio.Models;

public sealed class MaterialAuthoringData
{
    public static readonly string[] Maps = ["ColorMap", "MetalnessMap", "NormalMap", "RoughnessMap"];
    public static readonly string[] Patterns = ["Regular", "Organic"];
    public static readonly string[] Faces = ["Top", "Side", "Bottom"];
    public static readonly string[] AlphaModes = ["Overlay", "Transparency", "TintMask", "Opaque"];
    public static readonly string[] SharedProperties = [.. Maps, .. Maps.Select(map => map + "Content"), "EmissiveMaskContent", "MaterialPattern", "EmissiveStrength", "EmissiveTint", "StudsPerTile"];
    public static readonly string[] VariantProperties = ["BaseMaterial", "AlphaMode", "CustomPhysicalProperties", .. SharedProperties];
    public static readonly string[] DetailProperties = ["Face", .. SharedProperties];
    public string BaseMaterial { get; set; } = "Plastic";
    public string AlphaMode { get; set; } = "Overlay";
    public string Face { get; set; } = "Top";
    public string MaterialPattern { get; set; } = "Regular";
    public float EmissiveStrength { get; set; } = 1;
    public float[] EmissiveTint { get; set; } = [1, 1, 1];
    public float StudsPerTile { get; set; } = 4;
    public PhysicalPropertiesData? CustomPhysicalProperties { get; set; }
    public Dictionary<string, string> TextureUris { get; set; } = new(StringComparer.Ordinal);

    public static bool IsMaterialNode(SceneNode node) => node.Type is "MaterialVariant" or "TerrainDetail";
    public static string[] Properties(SceneNode node) => node.Type == "MaterialVariant" ? VariantProperties : DetailProperties;
    public static string MapKey(string property) => property == "EmissiveMaskContent" ? property : property.EndsWith("Content", StringComparison.Ordinal) ? property[..^7] : property;
    public static bool IsMap(string property) => property == "EmissiveMaskContent" || Maps.Contains(MapKey(property));
    public string GetUri(string property) => TextureUris.GetValueOrDefault(MapKey(property), string.Empty);
    public void SetUri(string property, string uri) => TextureUris[MapKey(property)] = uri;
    public static bool CanParent(SceneNode source, SceneNode parent) => source.Type switch
    {
        "MaterialVariant" => parent.Type is "MaterialService" or "Folder" or "ReplicatedStorage" or "ServerStorage" && source.Children.All(child => child.Type == "TerrainDetail" && child.Children.Count == 0),
        "TerrainDetail" => parent.Type == "MaterialVariant" && source.Children.Count == 0,
        "Folder" when parent.Type == "MaterialService" => MaterialFolder(source),
        _ => false
    };
    public static bool MaterialFolder(SceneNode node) => node.Type == "Folder" && node.Children.All(child => child.Type == "Folder" ? MaterialFolder(child) : child.Type == "MaterialVariant" && child.Children.All(detail => detail.Type == "TerrainDetail" && detail.Children.Count == 0));
}

namespace BullerStudio.Models;

public sealed class LocalHandleAdornmentData
{
    public static readonly string[] Shadings = ["Default", "Shaded", "XRay", "XRayShaded", "AlwaysOnTop"];
    public static readonly string[] CullingModes = ["Automatic", "Never"];
    public static readonly string[] CommonProperties = ["Adornee", "Color3", "Color", "Transparency", "Visible", "CFrame", "SizeRelativeOffset", "AlwaysOnTop", "ZIndex", "AdornCullingMode", "DoubleSided", "Shading"];
    public float[] Frame { get; set; } = SceneNode.IdentityCFrame();
    public float[] SizeRelativeOffset { get; set; } = [0, 0, 0];
    public float[] Size { get; set; } = [1, 1, 1];
    public float Radius { get; set; } = 1;
    public float[] ImageSize { get; set; } = [1,1];
    public string TargetSurface { get; set; } = "Front";
    public int HandlesFaces { get; set; } = 63;
    public int ArcAxes { get; set; } = 7;
    public string HandlesStyle { get; set; } = "Resize";
    public static readonly string[] HandlesStyles = ["Resize", "Movement"];
    public static readonly string[] ArcAxisNames = ["X", "Y", "Z"];
    public static readonly string[] TargetSurfaces = ["Right", "Top", "Back", "Left", "Bottom", "Front"];
    public float PyramidSize { get; set; } = 1;
    public int Sides { get; set; } = 4;
    public float Length { get; set; } = 1;
    public float Thickness { get; set; } = 1;
    public float[] WireframeScale { get; set; } = [1, 1, 1];
    public List<LocalWireframeLine> WireframeLines { get; set; } = [];
    public const int MaximumWireframeLines = 4096;
    public static readonly string[] WireframeMethods = ["AddLine", "AddLines", "AddPath", "Clear"];
    public float Height { get; set; } = 1;
    public float InnerRadius { get; set; }
    public float Angle { get; set; } = 360;
    public bool Hollow { get; set; }
    public float[] Color { get; set; } = [1, 1, 1];
    public float Transparency { get; set; }
    public bool Visible { get; set; } = true;
    public bool DoubleSided { get; set; }
    public bool AlwaysOnTop { get; set; }
    public int ZIndex { get; set; }
    public string AdornCullingMode { get; set; } = "Automatic";
    public string Shading { get; set; } = "Default";

    public static bool IsHandle(SceneNode? node) => node?.Type is "BoxHandleAdornment" or "SphereHandleAdornment" or "CylinderHandleAdornment" or "ConeHandleAdornment" or "PyramidHandleAdornment" or "LineHandleAdornment" or "WireframeHandleAdornment" or "ImageHandleAdornment";
    public static bool IsPartHandles(SceneNode? node) => node?.Type is "Handles" or "ArcHandles";
    public static bool IsLocalAdornment(SceneNode? node) => IsHandle(node) || IsPartHandles(node) || node?.Type == "SurfaceSelection";
    public static string[] Properties(SceneNode node) => node.Type switch
    {
        "SurfaceSelection" => ["Adornee", "Color3", "Color", "Transparency", "Visible", "TargetSurface"],
        "Handles" => ["Adornee", "Color3", "Color", "Transparency", "Visible", "Faces", "Style"],
        "ArcHandles" => ["Adornee", "Color3", "Color", "Transparency", "Visible", "Axes"],
        "ImageHandleAdornment" => [.. CommonProperties.Where(name => name != "Shading"), "Size", "Image", "ImageContent"],
        "BoxHandleAdornment" => [.. CommonProperties, "Size"],
        "CylinderHandleAdornment" => [.. CommonProperties, "Radius", "Height", "InnerRadius", "Angle"],
        "ConeHandleAdornment" => [.. CommonProperties, "Radius", "Height", "Hollow"],
        "PyramidHandleAdornment" => [.. CommonProperties, "Size", "Height", "Sides"],
        "LineHandleAdornment" => [.. CommonProperties.Where(name => name is not ("DoubleSided" or "Shading")), "Length", "Thickness"],
        "WireframeHandleAdornment" => [.. CommonProperties.Where(name => name is not ("DoubleSided" or "Shading")), "Scale", "Thickness"],
        _ => [.. CommonProperties, "Radius"]
    };
    public static bool CanTarget(SceneNode source, SceneNode? target) =>
        SceneNodeTypes.IsBasePart(target) || source.Type == "WireframeHandleAdornment" && target?.Type == "Terrain";
    public static bool CanParent(SceneNode source, string? parentType) => IsLocalAdornment(source)
        && (parentType is "Workspace" or "Folder" or "Configuration" or "Model" or "Actor" or "StarterGui" or "PlayerGui" or "ScreenGui" or "BillboardGui" or "SurfaceGui" || SceneNodeTypes.IsBasePartType(parentType))
        && source.Children.All(child => child.Type == "Folder" && IsFolderTree(child));
    private static bool IsFolderTree(SceneNode node) => node.Type == "Folder" && node.Children.All(IsFolderTree);
}

public sealed record LocalWireframeLine(float[] From, float[] To, float[] Color, float Transparency, float Thickness);

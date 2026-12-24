namespace BullerStudio.Models;

public sealed class InputActionData
{
    public static readonly string[] ActionTypes = ["Bool", "Direction1D", "Direction2D", "Direction3D", "ViewportPosition", "CFrame"];
    public static readonly string[] BindingTypes = ["Automatic", "Scriptable"];
    public static readonly string[] ContextProperties = ["Enabled", "Priority", "Sink"];
    public static readonly string[] ActionProperties = ["Enabled", "Type", "DisplayName", "PreferredBinding"];
    public static readonly string[] BindingProperties = ["Type", "DisplayName", "KeyCode", "DisplayImage"];
    public string Type { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string DisplayImageUri { get; set; } = string.Empty;
    public string KeyCode { get; set; } = "Unknown";
    public int Priority { get; set; }
    public bool Sink { get; set; }
    public static bool IsInputNode(SceneNode node) => node.Type is "InputContext" or "InputAction" or "InputBinding";
    public string GetTypeName(SceneNode node) => Type.Length == 0 ? node.Type == "InputBinding" ? "Automatic" : "Bool" : Type;
}

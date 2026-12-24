namespace BullerStudio.Models;

public sealed class StyleReferenceData
{
    public string SheetId { get; set; } = string.Empty;
    public int Priority { get; set; }
    public static bool IsReference(SceneNode? node) => node?.Type is "StyleDerive" or "StyleLink";
    public static bool IsLinkParentType(string? type) => type is "ScreenGui" or "BillboardGui" or "SurfaceGui" or "Frame" or "CanvasGroup" or "UICanvasGroup" or "ScrollingFrame" or "ViewportFrame" or "VideoFrame" or "ImageLabel" or "ImageButton" or "TextLabel" or "TextButton" or "TextBox";

    public static bool WouldCycle(SceneNode parent, SceneNode target, Func<string, SceneNode?> resolve, string? ignoredDerive = null)
    {
        var pending = new Stack<SceneNode>(); pending.Push(target);
        var visited = new HashSet<string>();
        while (pending.TryPop(out var sheet))
        {
            if (sheet.Id == parent.Id) return true;
            if (!visited.Add(sheet.Id)) continue;
            foreach (var derive in sheet.Children.Where(child => child.Type == "StyleDerive" && child.Id != ignoredDerive))
                if (derive.StyleReference is { SheetId.Length: > 0 } reference && resolve(reference.SheetId) is { Type: "StyleSheet" } next)
                    pending.Push(next);
        }
        return false;
    }

    public static bool DuplicateTarget(SceneNode parent, SceneNode derive, string targetId) =>
        targetId.Length > 0 && parent.Children.Any(child => child.Type == "StyleDerive" && child.Id != derive.Id && child.StyleReference?.SheetId == targetId);
}

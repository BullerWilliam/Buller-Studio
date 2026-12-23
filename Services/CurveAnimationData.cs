using BullerStudio.Models;

namespace BullerStudio.Services;

internal static class CurveAnimationData
{
    internal static bool IsDirectChild(SceneNode child) =>
        child.Type == "MarkerCurve" && child.Children.Count == 0
        || child.Type == "Folder" && child.Children.All(IsChannelNode);

    private static bool IsChannelNode(SceneNode child) => child.Type switch
    {
        "Folder" => child.Children.All(IsChannelNode),
        "Vector3Curve" or "EulerRotationCurve" or "CompositeValueCurve" => child.Children.All(node => node.Type == "FloatCurve" && node.Children.Count == 0),
        "FloatCurve" or "RotationCurve" or "ValueCurve" => child.Children.Count == 0,
        _ => false
    };

    internal static bool IsInside(SceneNode destination, IEnumerable<SceneNode> nodes) =>
        nodes.Any(node => node.Type == "CurveAnimation" && Contains(node, destination));

    private static bool Contains(SceneNode root, SceneNode destination) =>
        ReferenceEquals(root, destination) || root.Children.Any(child => Contains(child, destination));

    internal static bool CanInsert(SceneNode source, SceneNode destination) => destination.Type switch
    {
        "CurveAnimation" => IsDirectChild(source),
        "Folder" => IsChannelNode(source),
        "Vector3Curve" or "EulerRotationCurve" or "CompositeValueCurve" => source.Type == "FloatCurve" && source.Children.Count == 0,
        _ => false
    };

    internal static float Length(SceneNode clip)
    {
        var length = 0f;
        void Include(float time) { if (float.IsFinite(time) && time > length) length = time; }
        void Visit(SceneNode node)
        {
            if (node.Type == "ValueCurve" && node.ValueCurveKeys is { } values)
                foreach (var key in values) Include(key.Time);
            if (node.Type == "FloatCurve" && node.FloatCurveKeys is { } floats)
                foreach (var key in floats) Include(key.Time);
            if (node.Type == "RotationCurve" && node.RotationCurveKeys is { } rotations)
                foreach (var key in rotations) Include(key.Time);
            if (node.Type == "MarkerCurve" && node.MarkerCurvePoints is { } markers)
                foreach (var marker in markers) Include(marker.Time);
            foreach (var child in node.Children) Visit(child);
        }
        foreach (var child in clip.Children.Where(IsDirectChild)) Visit(child);
        return length;
    }
}

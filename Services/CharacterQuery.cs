using BullerStudio.Models;

namespace BullerStudio.Services;

internal static class CharacterQuery
{
    internal static SceneNode? FindPart(SceneNode? model, string name, Func<SceneNode,string?>? nameFor = null) =>
        model?.Type == "Model" ? model.Children.FirstOrDefault(node =>
            SceneNodeTypes.IsBasePart(node) && (nameFor is null ? node.Name : nameFor(node)) == name) : null;

    internal static double Distance(float[]? position, float[] point)
    {
        if (position is not { Length: 3 } || point.Length != 3 ||
            !position.All(float.IsFinite) || !point.All(float.IsFinite)) return 0;
        var dx = (double)position[0] - point[0];
        var dy = (double)position[1] - point[1];
        var dz = (double)position[2] - point[2];
        return Math.Sqrt(dx * dx + dy * dy + dz * dz);
    }

    internal static SceneNode? FindSeat(IEnumerable<SceneNode> nodes, SceneNode humanoid) =>
        humanoid.Type == "Humanoid" ? nodes.FirstOrDefault(node =>
            node.Type is ("Seat" or "VehicleSeat") && node.Occupant == humanoid.Id) : null;
}

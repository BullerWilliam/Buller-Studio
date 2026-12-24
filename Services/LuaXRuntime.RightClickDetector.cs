using BullerStudio.Models;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private const double RightClickMovementTolerance = 4;
    private (SceneNode Detector, SceneNode Player, double X, double Y)? rightClickDetectorPress;

    private bool IsLiveRightClickTarget(SceneNode? detector, SceneNode player) =>
        !simulationPaused && detector is { Type: "ClickDetector", Enabled: true }
        && project.Players.Children.Any(node => ReferenceEquals(node, player) && node.Type == "Player")
        && instances.ContainsKey(player.Id) && instances.ContainsKey(detector.Id)
        && GameProjectStore.Flatten(project.Workspace.Children).Any(node => ReferenceEquals(node, detector))
        && FindParentNode(detector) is { } parent && SceneNodeTypes.IsBasePart(parent);

    public void BeginRightClickDetectorPress(SceneNode? detector, SceneNode player, double x, double y, bool blocked)
    {
        CancelRightClickDetectorPress();
        if (!blocked && double.IsFinite(x) && double.IsFinite(y) && IsLiveRightClickTarget(detector, player))
            rightClickDetectorPress = (detector!, player, x, y);
    }

    public void UpdateRightClickDetectorPointer(double x, double y)
    {
        if (rightClickDetectorPress is not { } press) return;
        var dx = x - press.X;
        var dy = y - press.Y;
        if (!double.IsFinite(dx) || !double.IsFinite(dy) || dx * dx + dy * dy > RightClickMovementTolerance * RightClickMovementTolerance)
            CancelRightClickDetectorPress();
    }

    public void CompleteRightClickDetectorPress(SceneNode? detector, SceneNode player, double x, double y, bool blocked)
    {
        UpdateRightClickDetectorPointer(x, y);
        var press = rightClickDetectorPress;
        CancelRightClickDetectorPress();
        if (blocked || press is not { } candidate || !ReferenceEquals(candidate.Detector, detector)
            || !ReferenceEquals(candidate.Player, player) || !IsLiveRightClickTarget(detector, player))
            return;
        InvokeClickDetectorSignal(clickDetectorRightCallbacks, candidate.Detector.Id, player.Id);
    }

    public void CancelRightClickDetectorPress() => rightClickDetectorPress = null;
}

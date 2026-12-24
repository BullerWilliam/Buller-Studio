using System.Numerics;
using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private Func<SceneNode, Vector3, (Vector2 Point, Vector3 Position, Vector3 LookDirection, double Width, double Height)?>? localViewportProjection;

    public void SetLocalViewportProjection(Func<SceneNode, Vector3, (Vector2 Point, Vector3 Position, Vector3 LookDirection, double Width, double Height)?>? provider) =>
        localViewportProjection = provider;

    private void RegisterLocalWorldToViewportPoint(SceneNode node, Table instance)
    {
        instance.Set("WorldToViewportPoint", DynValue.NewCallback((_, args) =>
        {
            var index = SearchArgumentIndex(instance, args);
            if (!IsLiveInstance(node, instance) || args.Count != index + 1
                || !TryReadVector3(args[index], out var worldPoint))
                throw new ScriptRuntimeException("Camera:WorldToViewportPoint expects one finite Vector3 on a live Camera.");
            if (!ReferenceEquals(node, project.Workspace.Children.FirstOrDefault(child => child.Type == "Camera"))
                || localViewportProjection?.Invoke(node, worldPoint) is not { } projection)
                throw new ScriptRuntimeException("WorldToViewportPoint requires the local rendered camera.");
            var look = projection.LookDirection;
            var length = Math.Sqrt((double)look.X * look.X + (double)look.Y * look.Y + (double)look.Z * look.Z);
            var position = projection.Position;
            var point = projection.Point;
            if (!(length > 0) || !double.IsFinite(length) || !IsFinite(position)
                || !float.IsFinite(point.X) || !float.IsFinite(point.Y)
                || !double.IsFinite(projection.Width) || !double.IsFinite(projection.Height)
                || projection.Width <= 0 || projection.Height <= 0)
                throw new ScriptRuntimeException("The local viewport has an invalid projection.");
            var depth = (((double)worldPoint.X - position.X) * look.X
                + ((double)worldPoint.Y - position.Y) * look.Y
                + ((double)worldPoint.Z - position.Z) * look.Z) / length;
            if (!double.IsFinite(depth) || Math.Abs(depth) > float.MaxValue)
                throw new ScriptRuntimeException("The projected point has invalid depth.");
            var visible = depth > 0 && point.X >= 0 && point.X < projection.Width
                && point.Y >= 0 && point.Y < projection.Height;
            return DynValue.NewTuple(VectorValue([point.X, point.Y, (float)depth]), DynValue.NewBoolean(visible));
        }));
    }
}

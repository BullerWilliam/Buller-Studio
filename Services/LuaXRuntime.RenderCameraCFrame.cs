using System.Numerics;
using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private Func<SceneNode, (Vector3 Position, Vector3 LookDirection, Vector3 UpDirection)?>? localRenderedCameraPose;

    public void SetLocalRenderedCameraPose(Func<SceneNode, (Vector3 Position, Vector3 LookDirection, Vector3 UpDirection)?>? provider) =>
        localRenderedCameraPose = provider;

    private void RegisterLocalRenderCameraCFrame(SceneNode node, Table instance)
    {
        instance.Set("GetRenderCFrame", DynValue.NewCallback((_, args) =>
        {
            var index = SearchArgumentIndex(instance, args);
            if (!IsLiveInstance(node, instance) || args.Count != index)
                throw new ScriptRuntimeException("Camera:GetRenderCFrame expects no arguments on a live Camera.");
            if (!ReferenceEquals(node, project.Workspace.Children.FirstOrDefault(child => child.Type == "Camera"))
                || localRenderedCameraPose?.Invoke(node) is not { } pose)
                throw new ScriptRuntimeException("GetRenderCFrame requires the local rendered camera.");
            var viewBasis = Vector3.Cross(Vector3.Normalize(pose.LookDirection), Vector3.Normalize(pose.UpDirection));
            if (!IsFinite(viewBasis) || viewBasis.LengthSquared() <= 1e-12f
                || !CFrameDirection.TryLook(pose.Position, pose.LookDirection, pose.UpDirection, false, out var frame))
                throw new ScriptRuntimeException("The local rendered camera has an invalid view transform.");
            return MakeCFrame(frame);
        }));
    }
}

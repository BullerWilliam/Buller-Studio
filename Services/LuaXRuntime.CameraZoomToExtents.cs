using System.Numerics;
using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private void RegisterLocalCameraZoomToExtents(SceneNode node, Table instance)
    {
        instance.Set("ZoomToExtents", DynValue.NewCallback((_, args) =>
        {
            var index = SearchArgumentIndex(instance, args);
            if (!IsLiveInstance(node, instance) || args.Count != index + 2 ||
                !IsTypedValue(args[index], "CFrame") ||
                !cframeComponents.TryGetValue(args[index].Table, out var box) ||
                !CFrameDirection.IsRigid(box) || !TryReadVector3(args[index + 1], out var size) ||
                size.X < 0 || size.Y < 0 || size.Z < 0)
                throw new ScriptRuntimeException("ZoomToExtents expects a finite rigid CFrame and nonnegative Vector3 size.");
            SynchronizeInstances();
            if (!IsLiveInstance(node, instance)) throw new ScriptRuntimeException("ZoomToExtents requires a live Camera.");
            var pose = GetLocalViewportCameraProperty(node, "CFrame");
            if (!IsTypedValue(pose, "CFrame") || !cframeComponents.TryGetValue(pose.Table, out var camera) ||
                !CFrameDirection.IsRigid(camera))
                throw new ScriptRuntimeException("ZoomToExtents requires a valid local camera pose.");
            var viewport = GetLocalCameraViewportSize(node);
            var near = node.Type == "Camera" ? -GetLocalCameraNearPlaneZ(node) : ConfiguredLocalCameraNearPlane;
            if (!TryFitLocalCameraBox(camera, box, size, node.FieldOfView, viewport, near, out var fitted))
                throw new ScriptRuntimeException("ZoomToExtents cannot fit this box within the local camera limits.");
            return SetLocalViewportCameraProperty(node, "CFrame", MakeCFrame(fitted));
        }));
    }

    private static bool TryFitLocalCameraBox(float[] camera, float[] box, Vector3 size,
        float fov, Vector2 viewport, double near, out float[] fitted)
    {
        fitted = [];
        if (!float.IsFinite(fov) || fov is < 1 or > 120 || !float.IsFinite(viewport.X) ||
            !float.IsFinite(viewport.Y) || viewport.X <= 0 || viewport.Y <= 0 ||
            !double.IsFinite(near) || near <= 0)
            return false;
        var vertical = Math.Tan(fov * Math.PI / 360);
        var horizontal = vertical * ((double)viewport.X / viewport.Y);
        if (!double.IsFinite(horizontal) || horizontal <= 0) return false;
        var required = near;
        for (var corner = 0; corner < 8; corner++)
        {
            double x = size.X * ((corner & 1) == 0 ? -.5 : .5);
            double y = size.Y * ((corner & 2) == 0 ? -.5 : .5);
            double z = size.Z * ((corner & 4) == 0 ? -.5 : .5);
            double ox = box[3] * x + box[4] * y + box[5] * z;
            double oy = box[6] * x + box[7] * y + box[8] * z;
            double oz = box[9] * x + box[10] * y + box[11] * z;
            var right = camera[3] * ox + camera[6] * oy + camera[9] * oz;
            var up = camera[4] * ox + camera[7] * oy + camera[10] * oz;
            var back = camera[5] * ox + camera[8] * oy + camera[11] * oz;
            required = Math.Max(required, back + Math.Max(near, Math.Max(Math.Abs(right) / horizontal, Math.Abs(up) / vertical)));
        }
        // Keep exact boundary corners inside despite float storage and Euler round-tripping.
        var extent = Math.Max(Math.Max(size.X, size.Y), size.Z);
        var centerScale = Math.Max(Math.Abs(box[0]), Math.Max(Math.Abs(box[1]), Math.Abs(box[2])));
        required += Math.Max(.0001, Math.Max(centerScale, Math.Max(required, extent)) * .00002);
        if (!double.IsFinite(required)) return false;
        var result = (float[])camera.Clone();
        for (var axis = 0; axis < 3; axis++)
        {
            var position = box[axis] + required * camera[5 + axis * 3];
            if (!double.IsFinite(position) || Math.Abs(position) > 1000000) return false;
            result[axis] = (float)position;
        }
        fitted = result;
        return true;
    }
}

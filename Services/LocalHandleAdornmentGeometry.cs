using BullerStudio.Models;

namespace BullerStudio.Services;

public sealed record LocalHandlePreview(float[] WorldFrame, bool Sphere, float[] Size, float Radius, float[] Color, float Opacity);

public static class LocalHandleAdornmentGeometry
{
    public static bool TryCreate(SceneNode adornment, SceneNode target, out LocalHandlePreview preview)
    {
        preview = null!;
        if (!LocalHandleAdornmentData.IsHandle(adornment) || !SceneNodeTypes.IsBasePart(target) || adornment.Adornee != target.Id) return false;
        var data = adornment.LocalHandleAdornment ?? new LocalHandleAdornmentData();
        if (!data.Visible || !float.IsFinite(data.Transparency) || data.Transparency >= 1 || data.Transparency < 0
            || data.SizeRelativeOffset is not { Length: 3 } || !data.SizeRelativeOffset.All(float.IsFinite)
            || data.Color is not { Length: 3 } || !data.Color.All(value => float.IsFinite(value) && value >= 0 && value <= 1)
            || target.Size is not { Length: 3 } || !target.Size.All(value => float.IsFinite(value) && value >= 0)
            || !InstancePivotMath.TryFrame(target.Position, target.Rotation, out var targetFrame)
            || !CFrameDirection.IsRigid(data.Frame)) return false;
        var local = (float[])data.Frame.Clone();
        for (int i = 0; i < 3; i++)
            local[i] = (float)((double)local[i] + (double)data.SizeRelativeOffset[i] * target.Size[i] / 2);
        if (!CFrameDirection.TryCompose(targetFrame, local, false, out var world)) return false;
        bool sphere = adornment.Type == "SphereHandleAdornment";
        if (sphere ? !float.IsFinite(data.Radius) || data.Radius <= 0 : data.Size is not { Length: 3 } || !data.Size.All(value => float.IsFinite(value) && value > 0)) return false;
        preview = new(world, sphere, [.. data.Size], data.Radius, [.. data.Color], 1 - data.Transparency);
        return true;
    }
}

using System.Numerics;

namespace BullerStudio.Services;

internal static class ModelBoundsMath
{
    internal static bool TryGetBounds(IEnumerable<(Vector3 Center, Vector3 Size, Matrix4x4 Rotation)> parts,
        Vector3 origin, Matrix4x4 orientation, out float[] frame, out float[] size)
    {
        frame = [];
        size = [];
        if (!IsFinite(origin) || !IsFinite(orientation)) return false;
        var inverse = Matrix4x4.Transpose(orientation);
        var lower = new Vector3(float.PositiveInfinity);
        var upper = new Vector3(float.NegativeInfinity);
        var any = false;
        foreach (var part in parts)
        {
            if (!IsFinite(part.Center) || !IsFinite(part.Size) || !IsFinite(part.Rotation)) return false;
            any = true;
            var local = part.Rotation * inverse;
            var center = Vector3.TransformNormal(part.Center - origin, inverse);
            var half = Vector3.Abs(part.Size) * .5f;
            var extent = new Vector3(
                Math.Abs(local.M11) * half.X + Math.Abs(local.M21) * half.Y + Math.Abs(local.M31) * half.Z,
                Math.Abs(local.M12) * half.X + Math.Abs(local.M22) * half.Y + Math.Abs(local.M32) * half.Z,
                Math.Abs(local.M13) * half.X + Math.Abs(local.M23) * half.Y + Math.Abs(local.M33) * half.Z);
            var partLower = center - extent;
            var partUpper = center + extent;
            if (!IsFinite(partLower) || !IsFinite(partUpper)) return false;
            lower = Vector3.Min(lower, partLower);
            upper = Vector3.Max(upper, partUpper);
        }
        var boxCenter = any ? origin + Vector3.TransformNormal(lower * .5f + upper * .5f, orientation) : origin;
        var boxSize = any ? upper - lower : Vector3.Zero;
        if (!IsFinite(boxCenter) || !IsFinite(boxSize)) return false;
        frame = [boxCenter.X, boxCenter.Y, boxCenter.Z,
            orientation.M11, orientation.M21, orientation.M31,
            orientation.M12, orientation.M22, orientation.M32,
            orientation.M13, orientation.M23, orientation.M33];
        size = [boxSize.X, boxSize.Y, boxSize.Z];
        return true;
    }

    private static bool IsFinite(Vector3 value) =>
        float.IsFinite(value.X) && float.IsFinite(value.Y) && float.IsFinite(value.Z);

    private static bool IsFinite(Matrix4x4 value) =>
        IsFinite(new Vector3(value.M11, value.M12, value.M13)) &&
        IsFinite(new Vector3(value.M21, value.M22, value.M23)) &&
        IsFinite(new Vector3(value.M31, value.M32, value.M33));
}

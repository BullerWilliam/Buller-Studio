using BullerStudio.Models;
using System.Numerics;

namespace BullerStudio.Services;

internal static class AttachmentFrameMath
{
    internal static bool TryParentWorld(SceneNode attachment, Func<SceneNode, SceneNode?> parentFor,
        PivotToMath.ReadFrame localFrame, PivotToMath.ReadFrame worldFrame, out float[] frame)
    {
        frame = SceneNode.IdentityCFrame();
        if (!SceneNodeTypes.IsAttachment(attachment)) return false;
        var seen = new HashSet<SceneNode> { attachment };
        var chain = new List<SceneNode>();
        for (var parent = parentFor(attachment); parent is not null; parent = parentFor(parent))
        {
            if (!seen.Add(parent)) return false;
            if (SceneNodeTypes.IsAttachment(parent)) chain.Add(parent);
            else if (PivotToMath.IsPhysical(parent))
            {
                if (!worldFrame(parent, out frame) || !CFrameDirection.IsRigid(frame)) return false;
                break;
            }
        }
        for (var index = chain.Count - 1; index >= 0; index--)
        {
            if (!localFrame(chain[index], out var local) || !CFrameDirection.TryCompose(frame, local, false, out var next))
                return false;
            frame = next;
        }
        return true;
    }

    internal static bool TryWorld(SceneNode attachment, Func<SceneNode, SceneNode?> parentFor,
        PivotToMath.ReadFrame localFrame, PivotToMath.ReadFrame worldFrame, out float[] frame)
    {
        frame = [];
        return TryParentWorld(attachment, parentFor, localFrame, worldFrame, out var parent)
            && localFrame(attachment, out var local) && CFrameDirection.TryCompose(parent, local, false, out frame);
    }

    internal static bool TryLocal(SceneNode attachment, float[] target, bool worldSpace,
        Func<SceneNode, SceneNode?> parentFor, PivotToMath.ReadFrame localFrame, PivotToMath.ReadFrame worldFrame,
        out float[] position, out float[] rotation)
    {
        position = [];
        rotation = [];
        if (!SceneNodeTypes.IsAttachment(attachment) || !CFrameDirection.IsRigid(target)) return false;
        var local = target;
        if (worldSpace && (!TryParentWorld(attachment, parentFor, localFrame, worldFrame, out var parent)
            || !CFrameDirection.TryCompose(parent, target, true, out local))) return false;
        if (local.Take(3).Any(value => Math.Abs(value) > 1000000)) return false;
        position = local[..3];
        rotation = PivotToMath.Degrees(local);
        return rotation.All(float.IsFinite);
    }
    internal static bool TryAxis(float[] frame, bool secondary, out Vector3 axis)
    {
        axis = default;
        if (!CFrameDirection.IsRigid(frame)) return false;
        axis = secondary ? new Vector3(frame[4], frame[7], frame[10]) : new Vector3(frame[3], frame[6], frame[9]);
        return true;
    }

    internal static bool TryWithAxis(float[] frame, Vector3 requested, bool secondary, out float[] target)
    {
        target = [];
        var length = requested.Length();
        if (!TryAxis(frame, false, out var x) || !TryAxis(frame, true, out var y)
            || !float.IsFinite(length) || length < .00001f) return false;
        requested /= length;
        if (secondary)
        {
            y = requested - Vector3.Dot(requested, x) * x;
            if (y.LengthSquared() < .000001f) return false;
        }
        else
        {
            x = requested;
            y -= Vector3.Dot(y, x) * x;
            if (y.LengthSquared() < .000001f)
            {
                var fallback = Math.Abs(x.Y) < .9f ? Vector3.UnitY : Vector3.UnitZ;
                y = fallback - Vector3.Dot(fallback, x) * x;
            }
        }
        y = Vector3.Normalize(y);
        var z = Vector3.Normalize(Vector3.Cross(x, y));
        y = Vector3.Normalize(Vector3.Cross(z, x));
        target = [frame[0], frame[1], frame[2], x.X, y.X, z.X, x.Y, y.Y, z.Y, x.Z, y.Z, z.Z];
        return CFrameDirection.IsRigid(target);
    }
}

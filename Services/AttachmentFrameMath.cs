using BullerStudio.Models;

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
}

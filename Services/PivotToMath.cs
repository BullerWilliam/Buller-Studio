using BullerStudio.Models;
namespace BullerStudio.Services;

internal static class PivotToMath
{
    internal delegate bool ReadFrame(SceneNode node, out float[] frame);

    internal static bool TryMove(SceneNode root, float[] target, ReadFrame frameFor)
    {
        if (!IsPhysical(root) || !CFrameDirection.IsRigid(target) || !frameFor(root, out var from)
            || !CFrameDirection.IsRigid(from)) return false;
        if (from.SequenceEqual(target)) return false;
        var updates = new List<(SceneNode Node,float[] Position,float[] Rotation)>();
        foreach (var node in Walk(root).Where(IsPhysical))
        {
            if (!frameFor(node,out var frame) || !CFrameDirection.TryCompose(from,frame,true,out var relative)
                || !CFrameDirection.TryCompose(target,relative,false,out var next)
                || next.Take(3).Any(value => Math.Abs(value)>1000000)) return false;
            if (ReferenceEquals(node,root)) next=target;
            if(SceneNodeTypes.IsBasePart(node)&&node.BasePartPivotOffset is {} offset)
            {
                if(!CFrameDirection.TryInverse(offset,out var inverse)||!CFrameDirection.TryCompose(next,inverse,false,out var body)||body.Take(3).Any(value=>Math.Abs(value)>1000000))return false;
                next=body;
            }
            var rotation=Degrees(next);
            if (!rotation.All(float.IsFinite))return false;
            updates.Add((node,next[..3],rotation));
        }
        foreach(var (node,position,rotation) in updates)
        {
            node.Position=position;
            node.Rotation=rotation;
            if(SceneNodeTypes.IsModel(node))node.HasModelPivot=true;
        }
        return true;
    }

    internal static float[] Degrees(float[] frame)
    {
        var c=Math.Sqrt((double)frame[6]*frame[6]+(double)frame[7]*frame[7]);
        var x=Math.Atan2(-frame[8],c);
        var y=c>1e-6?Math.Atan2(frame[5],frame[11]):Math.Atan2(-frame[9],frame[3]);
        var z=c>1e-6?Math.Atan2(frame[6],frame[7]):0;
        return [(float)(x*180/Math.PI),(float)(y*180/Math.PI),(float)(z*180/Math.PI)];
    }

    internal static bool IsPhysical(SceneNode node)=>SceneNodeTypes.IsModel(node)||SceneNodeTypes.IsBasePart(node);
    internal static IEnumerable<SceneNode> Walk(SceneNode node)
    {
        yield return node;
        foreach(var child in node.Children)
            foreach(var descendant in Walk(child))yield return descendant;
    }
}

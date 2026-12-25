using System.Numerics;
namespace BullerStudio.Services;
public static class LocalAttachmentWorldGeometry
{
    public static float[] Resolve(float[] parentPosition,float[] parentRotation,float[] localPosition)
    {
        var p=new Vector3(parentPosition.Length>0?parentPosition[0]:0,parentPosition.Length>1?parentPosition[1]:0,parentPosition.Length>2?parentPosition[2]:0);
        var l=new Vector3(localPosition.Length>0?localPosition[0]:0,localPosition.Length>1?localPosition[1]:0,localPosition.Length>2?localPosition[2]:0);
        var r=new Vector3((parentRotation.Length>0?parentRotation[0]:0)*MathF.PI/180,(parentRotation.Length>1?parentRotation[1]:0)*MathF.PI/180,(parentRotation.Length>2?parentRotation[2]:0)*MathF.PI/180);
        var rotation=Matrix4x4.CreateRotationZ(r.Z)*Matrix4x4.CreateRotationX(r.X)*Matrix4x4.CreateRotationY(r.Y);
        var world=p+Vector3.TransformNormal(l,rotation);
        return [world.X,world.Y,world.Z];
    }
}

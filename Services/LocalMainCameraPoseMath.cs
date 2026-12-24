using System.Numerics;
using BullerStudio.Models;

namespace BullerStudio.Services;

internal static class LocalMainCameraPoseMath
{
    internal static bool TryRenderPose(SceneNode camera,out Vector3 position,out Vector3 look,out Vector3 up)
    {
        position=look=up=default;
        if(!InstancePivotMath.TryFrame(camera.Position,camera.Rotation,out var frame)||!CFrameDirection.IsRigid(frame))return false;
        position=new(frame[0],frame[1],frame[2]);look=new(-frame[5],-frame[8],-frame[11]);up=new(frame[4],frame[7],frame[10]);
        return true;
    }
}

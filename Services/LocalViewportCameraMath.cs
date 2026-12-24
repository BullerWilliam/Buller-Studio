using System.Numerics;
using BullerStudio.Models;

namespace BullerStudio.Services;

internal static class LocalViewportCameraMath
{
    internal static bool TryFrame(SceneNode camera,out float[] frame)=>InstancePivotMath.TryFrame(camera.Position,camera.Rotation,out frame);
    internal static bool TryProject(float[] frame,float fieldOfView,Vector3 world,out Vector3 point,out bool visible)
    {
        point=default;visible=false;
        if(!CFrameDirection.IsRigid(frame)||!float.IsFinite(fieldOfView)||fieldOfView<1||fieldOfView>120||
            !CFrameDirection.TryToObjectRigid(frame,world,true,out var local))return false;
        double depth=-local.Z;
        if(Math.Abs(depth)<1e-8){point=new(.5f,.5f,(float)depth);return true;}
        double scale=2*depth*Math.Tan(fieldOfView*Math.PI/360);
        var x=.5+local.X/scale;var y=.5-local.Y/scale;
        if(!double.IsFinite(x)||!double.IsFinite(y)||Math.Abs(x)>float.MaxValue||Math.Abs(y)>float.MaxValue)return false;
        point=new((float)x,(float)y,(float)depth);
        visible=depth>0&&x>=0&&x<=1&&y>=0&&y<=1;
        return true;
    }
}

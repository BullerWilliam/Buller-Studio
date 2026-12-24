using System.Numerics;
using BullerStudio.Models;

namespace BullerStudio.Services;

public static class LocalAuthoringFrameMath
{
    public static float[] GetVector(this LocalDragDetectorData data,string name)
    {
        if(name=="Orientation")return PivotToMath.Degrees(data.MotionFrame);
        if(name is "Axis" or "SecondaryAxis")
        {
            AttachmentFrameMath.TryAxis(data.MotionFrame,name=="Axis",out var v);return [v.X,v.Y,v.Z];
        }
        return data.Vectors.TryGetValue(name,out var vector)?[..vector]:[0,0,0];
    }
    public static bool TrySetVector(this LocalDragDetectorData data,string name,float[] vector)
    {
        if(vector.Length!=3||!vector.All(float.IsFinite)||name.StartsWith("World",StringComparison.Ordinal))return false;
        if(name=="Orientation")
        {
            if(!InstancePivotMath.TryFrame([0,0,0],vector.Select(v=>(float)Math.IEEERemainder(v,360)).ToArray(),out var frame)||!CFrameDirection.IsRigid(frame))return false;
            data.MotionFrame=frame;return true;
        }
        if(name is "Axis" or "SecondaryAxis")
        {
            var requested=new Vector3(vector[0],vector[1],vector[2]);
            var length=requested.Length();
            if(!float.IsFinite(length)||length<.00001f)return false;
            requested/=length;
            if(!AttachmentFrameMath.TryAxis(data.MotionFrame,false,out var x)||!AttachmentFrameMath.TryAxis(data.MotionFrame,true,out var y))return false;
            if(name=="Axis")
            {
                y=requested;x-=Vector3.Dot(x,y)*y;
                if(x.LengthSquared()<.000001f){var fallback=Math.Abs(y.X)<.9f?Vector3.UnitX:Vector3.UnitZ;x=fallback-Vector3.Dot(fallback,y)*y;}
            }
            else
            {
                x=requested-Vector3.Dot(requested,y)*y;
                if(x.LengthSquared()<.000001f)return false;
            }
            x=Vector3.Normalize(x);var z=Vector3.Normalize(Vector3.Cross(x,y));x=Vector3.Normalize(Vector3.Cross(y,z));
            if(!CFrameDirection.TryFromMatrix(Vector3.Zero,x,y,z,out var next))return false;
            data.MotionFrame=next;return true;
        }
        data.Vectors[name]=[..vector];return true;
    }
    public static bool TrySetVector(this LocalAccoutrementData data,string name,float[] vector)
    {
        if(vector.Length!=3||!vector.All(float.IsFinite)||!CFrameDirection.IsRigid(data.Frame))return false;
        if(name=="AttachmentPos"){data.Frame=[..vector,..data.Frame[3..]];return true;}
        var v=new Vector3(vector[0],vector[1],vector[2]);
        float[] frame;
        if(name=="AttachmentForward")
        {
            var up=new Vector3(data.Frame[4],data.Frame[7],data.Frame[10]);
            if(!CFrameDirection.TryLook(new Vector3(data.Frame[0],data.Frame[1],data.Frame[2]),v,up,false,out frame))return false;
        }
        else if(name is "AttachmentRight" or "AttachmentUp")
        {
            if(!AttachmentFrameMath.TryWithAxis(data.Frame,v,name=="AttachmentUp",out frame))return false;
        }
        else return false;
        data.Frame=frame;return true;
    }
}

using BullerStudio.Models;
using BullerStudio.Services;
using System.Numerics;
float[] identity=SceneNode.IdentityCFrame();
if(!AttachmentFrameMath.TryWithAxis(identity,new Vector3(1,2,0),true,out var secondary))throw new Exception("secondary");
Axis(secondary,Vector3.UnitX,Vector3.UnitY);
if(!AttachmentFrameMath.TryWithAxis(identity,Vector3.UnitZ,false,out var primary))throw new Exception("primary");
Axis(primary,Vector3.UnitZ,Vector3.UnitY);
if(!AttachmentFrameMath.TryWithAxis(identity,Vector3.UnitY,false,out var fallBack))throw new Exception("primary parallel fallback");
Axis(fallBack,Vector3.UnitY,Vector3.UnitZ);
if(AttachmentFrameMath.TryWithAxis(identity,Vector3.UnitX,true,out _))throw new Exception("degenerate secondary accepted");
if(AttachmentFrameMath.TryWithAxis(identity,Vector3.Zero,false,out _))throw new Exception("zero axis accepted");
if(!InstancePivotMath.TryFrame([3,5,7],[20,-40,15],out var frame))throw new Exception("frame");
if(!AttachmentFrameMath.TryWithAxis(frame,new Vector3(1,2,3),false,out var adjusted))throw new Exception("mixed");
if(!adjusted.Take(3).SequenceEqual(frame.Take(3)))throw new Exception("translation moved");
if(!AttachmentFrameMath.TryAxis(adjusted,false,out var axis)||Vector3.Distance(axis,Vector3.Normalize(new Vector3(1,2,3)))>.001f)throw new Exception("primary not requested");
if(!AttachmentFrameMath.TryAxis(adjusted,true,out var up)||Math.Abs(Vector3.Dot(axis,up))>.001f)throw new Exception("orthogonality");
Console.WriteLine("ATTACHMENT_LEGACY_FRAME_MATH_OK");
static void Axis(float[] frame,Vector3 x,Vector3 y)
{
    if(!AttachmentFrameMath.TryAxis(frame,false,out var a)||!AttachmentFrameMath.TryAxis(frame,true,out var b)
        ||Vector3.Distance(x,a)>.001f||Vector3.Distance(y,b)>.001f)throw new Exception("axis mismatch");
}

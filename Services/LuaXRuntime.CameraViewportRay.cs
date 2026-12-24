using System.Numerics;
using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private Func<SceneNode,(Matrix4x4 ScreenViewProjection,Vector3 Position,Vector3 LookDirection,double DpiScale,double Width,double Height)?>? localViewportRayFrame;
    public void SetLocalViewportRayFrame(Func<SceneNode,(Matrix4x4 ScreenViewProjection,Vector3 Position,Vector3 LookDirection,double DpiScale,double Width,double Height)?>? provider)=>
        localViewportRayFrame=provider;

    private static bool TryRenderedViewportRay(Matrix4x4 matrix,Vector3 position,Vector3 look,double dpi,double width,double height,
        double x,double y,double depth,out RayGeometry ray)
    {
        ray=default;
        if(!IsFinite(position)||!IsFinite(look)||!double.IsFinite(dpi)||dpi<=0||!double.IsFinite(width)||width<=0||
           !double.IsFinite(height)||height<=0||!double.IsFinite(x)||!double.IsFinite(y)||!double.IsFinite(depth)||
           Math.Abs(x)>1e6||Math.Abs(y)>1e6||Math.Abs(depth)>1e6||
           !new[]{matrix.M11,matrix.M12,matrix.M13,matrix.M14,matrix.M21,matrix.M22,matrix.M23,matrix.M24,
                  matrix.M31,matrix.M32,matrix.M33,matrix.M34,matrix.M41,matrix.M42,matrix.M43,matrix.M44}.All(float.IsFinite)||
           matrix.M14==0&&matrix.M24==0&&matrix.M34==0)return false;
        var determinant=matrix.GetDeterminant();
        if(!float.IsFinite(determinant)||determinant==0)return false;
        double sx=x*dpi,sy=y*dpi;
        // The rendered row-major matrix produces screen XY after division by W and DPI.
        // Each requested pixel defines two projection planes; their intersection is the perspective ray.
        double ax=matrix.M11-sx*matrix.M14,ay=matrix.M21-sx*matrix.M24,az=matrix.M31-sx*matrix.M34;
        double bx=matrix.M12-sy*matrix.M14,by=matrix.M22-sy*matrix.M24,bz=matrix.M32-sy*matrix.M34;
        double dx=ay*bz-az*by,dy=az*bx-ax*bz,dz=ax*by-ay*bx;
        double length=Math.Sqrt(dx*dx+dy*dy+dz*dz);
        if(!double.IsFinite(length)||length<=0)return false;
        dx/=length;dy/=length;dz/=length;
        double alignment=dx*look.X+dy*look.Y+dz*look.Z;
        if(!double.IsFinite(alignment)||alignment==0)return false;
        if(alignment<0){dx=-dx;dy=-dy;dz=-dz;}
        var direction=new Vector3((float)dx,(float)dy,(float)dz);
        var origin=new Vector3((float)(position.X+dx*depth),(float)(position.Y+dy*depth),(float)(position.Z+dz*depth));
        if(!IsFinite(origin)||!IsFinite(direction))return false;
        ray=new(origin,direction);return true;
    }

    private void RegisterLocalViewportRays(SceneNode node,Table instance)
    {
        foreach(var name in new[]{"ViewportPointToRay","ScreenPointToRay"})
            instance.Set(name,DynValue.NewCallback((_,args)=>
            {
                var i=SearchArgumentIndex(instance,args);
                if(!IsLiveInstance(node,instance)||args.Count<i+2||args.Count>i+3||args[i].Type!=DataType.Number||args[i+1].Type!=DataType.Number||
                   args.Count==i+3&&args[i+2].Type!=DataType.Number)
                    throw new ScriptRuntimeException($"Camera:{name} expects finite x, y and optional depth.");
                var depth=args.Count==i+3?args[i+2].Number:0;
                if(!double.IsFinite(args[i].Number)||!double.IsFinite(args[i+1].Number)||!double.IsFinite(depth)||
                   Math.Abs(args[i].Number)>1e6||Math.Abs(args[i+1].Number)>1e6||Math.Abs(depth)>1e6)
                    throw new ScriptRuntimeException($"Camera:{name} coordinates exceed local finite bounds.");
                if(!ReferenceEquals(node,project.Workspace.Children.FirstOrDefault(child=>child.Type=="Camera"))||
                   localViewportRayFrame?.Invoke(node) is not {} frame||
                   !TryRenderedViewportRay(frame.ScreenViewProjection,frame.Position,frame.LookDirection,frame.DpiScale,frame.Width,frame.Height,
                       args[i].Number,args[i+1].Number,depth,out var ray))
                    throw new ScriptRuntimeException($"{name} requires a valid local rendered perspective camera.");
                return MakeRay(ray);
            }));
        // GuiService:GetGuiInset() is zero for this local host, so the two coordinate spaces coincide.
        instance.Set("WorldToScreenPoint",instance.Get("WorldToViewportPoint"));
    }
}

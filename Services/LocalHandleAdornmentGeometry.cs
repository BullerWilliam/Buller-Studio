using System.Numerics;
using BullerStudio.Models;

namespace BullerStudio.Services;

public sealed record LocalHandlePreview(float[] WorldFrame, bool Sphere, float[] Size, float Radius, float[] Color, float Opacity, Vector3[]? RadialTriangles = null, Vector3? LineEnd = null, float LineThickness = 0, float[]? ImageSize = null, string? ImageAsset = null, bool ImageDoubleSided = false);

public static class LocalHandleAdornmentGeometry
{
    public static bool TryCreate(SceneNode adornment, SceneNode target, out LocalHandlePreview preview)
    {
        preview = null!;
        if (!LocalHandleAdornmentData.IsLocalAdornment(adornment) || adornment.Type == "WireframeHandleAdornment" || LocalHandleAdornmentData.IsPartHandles(adornment) || !SceneNodeTypes.IsBasePart(target) || adornment.Adornee != target.Id) return false;
        var data = adornment.LocalHandleAdornment ?? new LocalHandleAdornmentData();
        if (!data.Visible || !float.IsFinite(data.Transparency) || data.Transparency >= 1 || data.Transparency < 0
            || data.SizeRelativeOffset is not { Length: 3 } || !data.SizeRelativeOffset.All(float.IsFinite)
            || data.Color is not { Length: 3 } || !data.Color.All(value => float.IsFinite(value) && value >= 0 && value <= 1)
            || target.Size is not { Length: 3 } || !target.Size.All(value => float.IsFinite(value) && value >= 0)
            || !InstancePivotMath.TryFrame(target.Position, target.Rotation, out var targetFrame)
            || !CFrameDirection.IsRigid(data.Frame)) return false;
        if (adornment.Type == "SurfaceSelection")
        {
            if (!TrySurfaceTriangles(target.Size,data.TargetSurface,out var face)) return false;
            preview=new(targetFrame,false,[..target.Size],0,[..data.Color],1-data.Transparency,face);
            return true;
        }
        var local = (float[])data.Frame.Clone();
        for (int i = 0; i < 3; i++)
            local[i] = (float)((double)local[i] + (double)data.SizeRelativeOffset[i] * target.Size[i] / 2);
        if (!CFrameDirection.TryCompose(targetFrame, local, false, out var world)) return false;
        if(adornment.Type=="ImageHandleAdornment")
        {
            if(data.ImageSize is not {Length:2}||!data.ImageSize.All(value=>float.IsFinite(value)&&value>0)||LocalImageAdornmentAsset.LocalPath(adornment.Asset) is not {} imagePath)return false;
            preview=new(world,false,[],0,[..data.Color],1-data.Transparency,ImageSize:[..data.ImageSize],ImageAsset:imagePath,ImageDoubleSided:data.DoubleSided);
            return true;
        }
        bool sphere = adornment.Type == "SphereHandleAdornment";
        Vector3[]? radial = null;
        Vector3? lineEnd = null;
        if (adornment.Type == "LineHandleAdornment")
        {
            if (!float.IsFinite(data.Length) || data.Length <= 0 || !float.IsFinite(data.Thickness) || data.Thickness <= 0) return false;
            lineEnd = new Vector3(0,0,-data.Length);
        }
        else if (adornment.Type == "PyramidHandleAdornment")
        {
            if (!TryPyramidTriangles(data, out radial)) return false;
        }
        else if (adornment.Type is "CylinderHandleAdornment" or "ConeHandleAdornment")
        {
            if (!TryRadialTriangles(adornment.Type, data, out radial)) return false;
        }
        else if (sphere ? !float.IsFinite(data.Radius) || data.Radius <= 0 : data.Size is not { Length: 3 } || !data.Size.All(value => float.IsFinite(value) && value > 0)) return false;
        preview = new(world, sphere, [.. data.Size], data.Radius, [.. data.Color], 1 - data.Transparency, radial, lineEnd, data.Thickness);
        return true;
    }

    private static bool TrySurfaceTriangles(float[] size,string face,out Vector3[] triangles)
    {
        triangles=[];
        if(size.Any(value=>value<=0) || !AxisFaceGeometry.TryFace(face,out var normal))return false;
        var dimensions=new Vector3(size[0],size[1],size[2]);
        var u=Math.Abs(normal.X)>0?Vector3.UnitY:Vector3.UnitX;
        var v=Vector3.Cross(normal,u);
        var halfU=u*Vector3.Dot(Vector3.Abs(u),dimensions)/2;
        var halfV=v*Vector3.Dot(Vector3.Abs(v),dimensions)/2;
        float offset=Vector3.Dot(Vector3.Abs(normal),dimensions)/2;
        var center=normal*(offset+Math.Clamp(offset*.0001f,.0001f,.01f));
        var a=center-halfU-halfV;var b=center+halfU-halfV;var c=center+halfU+halfV;var d=center-halfU+halfV;
        triangles=[a,b,c,a,c,d];
        return triangles.All(point=>float.IsFinite(point.X)&&float.IsFinite(point.Y)&&float.IsFinite(point.Z));
    }

    private static bool TryPyramidTriangles(LocalHandleAdornmentData data, out Vector3[] triangles)
    {
        triangles = [];
        if (!float.IsFinite(data.PyramidSize) || data.PyramidSize <= 0 || !float.IsFinite(data.Height) || data.Height <= 0 || data.Sides is < 3 or > 32) return false;
        double radius = data.PyramidSize / (2 * Math.Sin(Math.PI / data.Sides));
        if (radius > float.MaxValue) return false;
        var points = new List<Vector3>();
        var tip = new Vector3(0,0,-data.Height/2);
        var center = new Vector3(0,0,data.Height/2);
        Vector3 Corner(int i)
        {
            double angle = 2 * Math.PI * i / data.Sides + Math.PI / data.Sides;
            return new((float)(radius * Math.Cos(angle)), (float)(radius * Math.Sin(angle)), center.Z);
        }
        for (int i=0;i<data.Sides;i++)
        {
            var a=Corner(i); var b=Corner(i+1);
            points.AddRange([tip,b,a,center,a,b]);
        }
        triangles=points.ToArray();
        return true;
    }

    private static bool TryRadialTriangles(string type, LocalHandleAdornmentData data, out Vector3[] triangles)
    {
        triangles = [];
        if (!float.IsFinite(data.Radius) || data.Radius <= 0 || !float.IsFinite(data.Height) || data.Height <= 0) return false;
        bool cone = type == "ConeHandleAdornment";
        float angle = cone ? 360 : data.Angle;
        float inner = cone ? 0 : data.InnerRadius;
        if (!float.IsFinite(angle) || angle <= 0 || angle > 360 || !float.IsFinite(inner) || inner < 0 || inner >= data.Radius) return false;
        int segments = Math.Max(1, (int)Math.Ceiling(32 * (double)angle / 360));
        float half = data.Height / 2;
        var points = new List<Vector3>();
        Vector3 Ring(float radius, int step, float z)
        {
            double radians = Math.PI * 2 * angle / 360 * step / segments;
            return new((float)(radius * Math.Cos(radians)), (float)(radius * Math.Sin(radians)), z);
        }
        void Triangle(Vector3 a, Vector3 b, Vector3 c) { points.Add(a); points.Add(b); points.Add(c); }
        void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d) { Triangle(a,b,c); Triangle(a,c,d); }
        var frontCenter = new Vector3(0,0,-half);
        var backCenter = new Vector3(0,0,half);
        for (int i = 0; i < segments; i++)
        {
            var a = Ring(data.Radius,i,-half); var b = Ring(data.Radius,i+1,-half);
            var c = Ring(data.Radius,i+1,half); var d = Ring(data.Radius,i,half);
            if (cone)
            {
                Triangle(frontCenter,c,d);
                if (!data.Hollow) Triangle(backCenter,d,c);
                continue;
            }
            Quad(a,b,c,d);
            if (inner > 0)
            {
                var ia = Ring(inner,i,-half); var ib = Ring(inner,i+1,-half);
                var ic = Ring(inner,i+1,half); var id = Ring(inner,i,half);
                Quad(ia,id,ic,ib);
                Quad(ia,ib,b,a);
                Quad(id,d,c,ic);
            }
            else
            {
                Triangle(frontCenter,b,a);
                Triangle(backCenter,d,c);
            }
        }
        if (!cone && angle < 360)
        {
            Quad(Ring(inner,0,-half),Ring(data.Radius,0,-half),Ring(data.Radius,0,half),Ring(inner,0,half));
            Quad(Ring(inner,segments,-half),Ring(inner,segments,half),Ring(data.Radius,segments,half),Ring(data.Radius,segments,-half));
        }
        triangles = points.ToArray();
        return true;
    }
}

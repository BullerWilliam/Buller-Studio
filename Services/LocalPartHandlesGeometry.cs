using System.Numerics;
using BullerStudio.Models;

namespace BullerStudio.Services;

public sealed record PartHandleMarker(string Face,Vector3 Center,Vector3 Tip,float Radius,bool Arrow);
public sealed record PartHandleArc(string Axis,Vector3 From,Vector3 To);
public sealed record PartHandlesPreview(PartHandleMarker[] Markers,PartHandleArc[] Arcs,float[] Color,float Opacity);

public static class LocalPartHandlesGeometry
{
    public static bool TryCreate(SceneNode adornment,SceneNode target,out PartHandlesPreview preview)
    {
        preview=null!;
        if(!LocalHandleAdornmentData.IsPartHandles(adornment)||!SceneNodeTypes.IsBasePart(target)||adornment.Adornee!=target.Id
           ||target.Size is not {Length:3}||!target.Size.All(value=>float.IsFinite(value)&&value>0)
           ||!InstancePivotMath.TryFrame(target.Position,target.Rotation,out var frame))return false;
        var data=adornment.LocalHandleAdornment??new LocalHandleAdornmentData();
        if(!data.Visible||!float.IsFinite(data.Transparency)||data.Transparency<0||data.Transparency>=1||data.Color is not {Length:3}||!data.Color.All(value=>float.IsFinite(value)&&value>=0&&value<=1))return false;
        var dimensions=new Vector3(target.Size[0],target.Size[1],target.Size[2]);
        var radius=Math.Clamp(target.Size.Max()*.06f,.1f,1.5f);
        var markers=new List<PartHandleMarker>();
        var arcs=new List<PartHandleArc>();
        if(adornment.Type=="Handles")
        {
            bool arrow=data.HandlesStyle=="Movement";
            if(!arrow&&data.HandlesStyle!="Resize")return false;
            for(int i=0;i<AxisFaceGeometry.FaceNames.Length;i++)
            {
                if((data.HandlesFaces&(1<<i))==0||!AxisFaceGeometry.TryFace(AxisFaceGeometry.FaceNames[i],out var normal))continue;
                var center=normal*(Vector3.Dot(Vector3.Abs(normal),dimensions)/2+radius*2);
                var tip=center+normal*radius*4;
                if(!CFrameDirection.TryPointToWorld(frame,center,out var world)||!CFrameDirection.TryPointToWorld(frame,tip,out var worldTip))continue;
                markers.Add(new(AxisFaceGeometry.FaceNames[i],world,worldTip,radius,arrow));
            }
        }
        else
        {
            double length=Math.Sqrt((double)dimensions.X*dimensions.X+(double)dimensions.Y*dimensions.Y+(double)dimensions.Z*dimensions.Z)/2+radius*2;
            if(length>float.MaxValue)return false;
            float ring=(float)length;
            for(int i=0;i<AxisFaceGeometry.AxisNames.Length;i++)
            {
                if((data.ArcAxes&(1<<i))==0||!AxisFaceGeometry.TryAxis(AxisFaceGeometry.AxisNames[i],out var normal))continue;
                var u=i==0?Vector3.UnitY:Vector3.UnitX;
                var v=Vector3.Cross(normal,u);
                Vector3 Point(int step)
                {
                    double angle=2*Math.PI*step/48;
                    return ring*((float)Math.Cos(angle)*u+(float)Math.Sin(angle)*v);
                }
                for(int step=0;step<48;step++)
                    if(CFrameDirection.TryPointToWorld(frame,Point(step),out var a)&&CFrameDirection.TryPointToWorld(frame,Point(step+1),out var b))
                        arcs.Add(new(AxisFaceGeometry.AxisNames[i],a,b));
            }
        }
        preview=new(markers.ToArray(),arcs.ToArray(),[..data.Color],1-data.Transparency);
        return true;
    }
}

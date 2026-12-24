using System.Numerics;
using BullerStudio.Models;

namespace BullerStudio.Services;

public sealed record WireframeLinePreview(Vector3 From,Vector3 To,float R,float G,float B,float Opacity,float Thickness);
public static class LocalWireframeAdornmentGeometry
{
    public static WireframeLinePreview[] Create(SceneNode adornment, SceneNode? target)
    {
        if (adornment.Type != "WireframeHandleAdornment" || adornment.LocalHandleAdornment is not { } data || !data.Visible
            || !CFrameDirection.IsRigid(data.Frame) || data.WireframeScale is not { Length: 3 } || !data.WireframeScale.All(float.IsFinite)
            || data.SizeRelativeOffset is not { Length: 3 } || !data.SizeRelativeOffset.All(float.IsFinite)) return [];
        var frame = (float[])data.Frame.Clone();
        if (adornment.Adornee.Length > 0)
        {
            if (target is null || target.Id != adornment.Adornee || !LocalHandleAdornmentData.CanTarget(adornment,target)) return [];
            if (target.Type != "Terrain")
            {
                if (!InstancePivotMath.TryFrame(target.Position,target.Rotation,out var targetFrame) || target.Size is not { Length:3 } || !target.Size.All(float.IsFinite)) return [];
                for (int i=0;i<3;i++) frame[i] = (float)((double)frame[i] + (double)data.SizeRelativeOffset[i] * target.Size[i]/2);
                if (!CFrameDirection.TryCompose(targetFrame,frame,false,out var world)) return [];
                frame=world;
            }
        }
        bool Point(float[] values,out Vector3 result)
        {
            result=default;
            return values is { Length:3 } && values.All(float.IsFinite)
                && CFrameDirection.TryPointToWorld(frame,new Vector3(values[0]*data.WireframeScale[0],values[1]*data.WireframeScale[1],values[2]*data.WireframeScale[2]),out result);
        }
        var result=new List<WireframeLinePreview>();
        foreach (var line in data.WireframeLines.Take(LocalHandleAdornmentData.MaximumWireframeLines))
        {
            if (line.Color is not { Length:3 } || !line.Color.All(value => float.IsFinite(value) && value>=0 && value<=1)
                || !float.IsFinite(line.Transparency) || line.Transparency<0 || line.Transparency>=1 || !float.IsFinite(line.Thickness) || line.Thickness<=0
                || !Point(line.From,out var from) || !Point(line.To,out var to) || from==to) continue;
            result.Add(new(from,to,line.Color[0],line.Color[1],line.Color[2],1-line.Transparency,line.Thickness));
        }
        return result.ToArray();
    }
}

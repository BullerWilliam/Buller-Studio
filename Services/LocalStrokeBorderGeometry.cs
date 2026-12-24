using BullerStudio.Models;

namespace BullerStudio.Services;

public static class LocalStrokeBorderGeometry
{
    public static bool ValidPosition(string? position)=>position is "Outer" or "Center" or "Inner";
    public static float[] NormalizeOffset(float[]? offset)=>
        offset is {Length:2}&&offset.All(float.IsFinite)?[Math.Clamp(offset[0],-100,100),Math.Clamp(offset[1],-1000000,1000000)]:[0,0];

    public static (double X,double Y,double Width,double Height,double Thickness)? Resolve(SceneNode stroke,double width,double height)
    {
        if(!double.IsFinite(width)||!double.IsFinite(height)||width<=0||height<=0)return null;
        var thickness=LocalStrokeSizing.BorderThickness(stroke,width,height);
        if(thickness<=0||!double.IsFinite(thickness))return null;
        var offset=NormalizeOffset(stroke.StrokeBorderOffset);
        var delta=Math.Clamp(offset[0]*Math.Min(width,height)+offset[1],-1000000,1000000);
        var expansion=delta+(stroke.StrokeBorderPosition switch {"Inner"=>0,"Center"=>thickness/2,_=>thickness});
        var w=width+expansion*2;var h=height+expansion*2;
        if(!double.IsFinite(w)||!double.IsFinite(h)||w<=0||h<=0)return null;
        return (-expansion,-expansion,w,h,thickness);
    }
}

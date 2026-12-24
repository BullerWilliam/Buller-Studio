using BullerStudio.Models;

namespace BullerStudio.Services;

public static class LocalStrokeSizing
{
    private static double Resolve(SceneNode stroke,double reference)
    {
        if(!float.IsFinite(stroke.StrokeThickness)||stroke.StrokeThickness<=0)return 0;
        if(stroke.Type!="UIStroke"||stroke.StrokeSizingMode!="ScaledSize")return stroke.StrokeThickness;
        if(!double.IsFinite(reference)||reference<=0)return 0;
        return Math.Min(10000,stroke.StrokeThickness*reference);
    }

    public static double BorderThickness(SceneNode stroke,double width,double height)=>Resolve(stroke,Math.Min(width,height));
    public static double TextThickness(SceneNode stroke,double fontSize)=>Resolve(stroke,fontSize);
}

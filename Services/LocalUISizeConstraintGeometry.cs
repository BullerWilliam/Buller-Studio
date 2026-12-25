namespace BullerStudio.Services;
public static class LocalUISizeConstraintGeometry
{
    public static (double Width,double Height) Clamp(double width,double height,float[] min,float[] max)
    {
        if(min.Length<2||max.Length<2)return(width,height);
        return (Math.Clamp(width,Math.Max(0,min[0]),Math.Max(min[0],max[0])),Math.Clamp(height,Math.Max(0,min[1]),Math.Max(min[1],max[1])));
    }
}

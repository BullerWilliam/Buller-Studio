namespace BullerStudio.Services;

public static class LocalTextSizeConstraintGeometry
{
    public static (double Min,double Max) Bounds(double min,double max)
    {
        min=double.IsFinite(min)?Math.Clamp(min,1,1000):1;
        max=double.IsFinite(max)?Math.Clamp(max,min,1000):min;
        return (min,max);
    }
    public static double Clamp(double value,double min,double max)=>Math.Clamp(double.IsFinite(value)?value:min,min,max);
}

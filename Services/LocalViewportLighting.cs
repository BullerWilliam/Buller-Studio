namespace BullerStudio.Services;

public static class LocalViewportLighting
{
    public static bool ValidDirection(float[]? value)=>value is {Length:3}&&value.All(float.IsFinite);

    public static double[]? Direction(float[]? value)
    {
        if(!ValidDirection(value))return null;
        var vector=value!;
        var length=Math.Sqrt((double)vector[0]*vector[0]+(double)vector[1]*vector[1]+(double)vector[2]*vector[2]);
        return length==0||!double.IsFinite(length)?null:[vector[0]/length,vector[1]/length,vector[2]/length];
    }
}

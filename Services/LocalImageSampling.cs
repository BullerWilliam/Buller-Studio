namespace BullerStudio.Services;

public static class LocalImageSampling
{
    public static bool ValidPair(float[]? value)=>value is {Length:2}&&value.All(float.IsFinite);

    public static (double Width,double Height) ResolveTileSize(float[]? scale,float[]? offset,double width,double height)
    {
        if(!ValidPair(scale))scale=[1,1];
        if(!ValidPair(offset))offset=[0,0];
        static double Resolve(double dimension,float scale,float offset)
        {
            if(!double.IsFinite(dimension)||dimension<0)dimension=0;
            var value=dimension*scale+offset;
            return double.IsFinite(value)?Math.Clamp(value,1,1000000):1;
        }
        return (Resolve(width,scale![0],offset![0]),Resolve(height,scale[1],offset[1]));
    }
}

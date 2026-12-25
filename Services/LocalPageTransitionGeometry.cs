namespace BullerStudio.Services;

public static class LocalPageTransitionGeometry
{
    public static (double X,double Y) Offset(double progress,int direction,double width,double height,bool vertical,bool incoming)
    {
        var p=Math.Clamp(progress,0,1);
        var d=direction==0?1:Math.Sign(direction);
        var distance=(vertical?height:width)*(incoming?1-p:p)*d;
        return vertical?(0,distance):(distance,0);
    }
}

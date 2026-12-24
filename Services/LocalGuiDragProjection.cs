namespace BullerStudio.Services;

public static class LocalGuiDragProjection
{
    public static bool ValidAxis(float[]? axis)=>axis is {Length:2}&&axis.All(float.IsFinite)&&(axis[0]!=0||axis[1]!=0);

    public static (double X,double Y) Project(string style,float[]? axis,double rotation,double deltaX,double deltaY)
    {
        if(!double.IsFinite(deltaX)||!double.IsFinite(deltaY))return (0,0);
        if(style=="TranslatePlane")return (deltaX,deltaY);
        if(style!="TranslateLine"||!ValidAxis(axis)||!double.IsFinite(rotation))return (0,0);
        var a=axis!;
        var length=Math.Sqrt((double)a[0]*a[0]+(double)a[1]*a[1]);
        var x=a[0]/length;
        var y=a[1]/length;
        var radians=Math.IEEERemainder(rotation,360)*Math.PI/180;
        var cos=Math.Cos(radians);
        var sin=Math.Sin(radians);
        var directionX=x*cos-y*sin;
        var directionY=x*sin+y*cos;
        var projection=deltaX*directionX+deltaY*directionY;
        if(!double.IsFinite(projection))return (0,0);
        return (projection*directionX,projection*directionY);
    }
}

namespace BullerStudio.Services;

public static class LocalGuiBorderGeometry
{
    public static (double X,double Y,double Width,double Height) Resolve(double width,double height,double thickness,string mode)
    {
        var outside=mode switch {"Inset"=>0,"Middle"=>thickness/2,_=>thickness};
        return (-outside,-outside,width+outside*2,height+outside*2);
    }
}

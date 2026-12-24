namespace BullerStudio.Services;

public static class LocalScrollInset
{
    public sealed record Geometry(double WindowWidth,double WindowHeight,double CanvasWidth,double CanvasHeight);
    public static bool ValidMode(string? mode)=>mode is "None" or "ScrollBar" or "Always";
    public static double Reserve(string? mode,bool visible,double thickness)=>mode=="Always"||mode=="ScrollBar"&&visible?Math.Clamp(double.IsFinite(thickness)?thickness:0,0,100):0;
    public static Geometry Resolve(double width,double height,double requestedWidth,double requestedHeight,double thickness,string verticalMode,string horizontalMode,bool verticalVisible,bool horizontalVisible)
    {
        width=double.IsFinite(width)?Math.Max(0,width):0;height=double.IsFinite(height)?Math.Max(0,height):0;
        requestedWidth=double.IsFinite(requestedWidth)?requestedWidth:width;requestedHeight=double.IsFinite(requestedHeight)?requestedHeight:height;
        var reserveWidth=Math.Min(width,Reserve(verticalMode,verticalVisible,thickness));
        var reserveHeight=Math.Min(height,Reserve(horizontalMode,horizontalVisible,thickness));
        var windowWidth=width-reserveWidth;var windowHeight=height-reserveHeight;
        return new(windowWidth,windowHeight,Math.Max(windowWidth,requestedWidth-reserveWidth),Math.Max(windowHeight,requestedHeight-reserveHeight));
    }
}

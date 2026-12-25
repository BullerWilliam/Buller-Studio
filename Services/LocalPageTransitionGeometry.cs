namespace BullerStudio.Services;

public static class LocalPageTransitionGeometry
{
    public static bool ValidStyle(string? style) => style is "Linear" or "Sine" or "Back" or "Bounce" or "Quad" or "Quart" or "Quint" or "Elastic" or "Exponential" or "Circular" or "Cubic";
    public static bool ValidDirection(string? direction) => direction is "In" or "Out" or "InOut";

    public static double Ease(double value, string style, string direction)
    {
        var x = Math.Clamp(value, 0, 1);
        static double BounceOut(double t) => t < 1 / 2.75 ? 7.5625 * t * t : t < 2 / 2.75 ? 7.5625 * (t -= 1.5 / 2.75) * t + .75 : t < 2.5 / 2.75 ? 7.5625 * (t -= 2.25 / 2.75) * t + .9375 : 7.5625 * (t -= 2.625 / 2.75) * t + .984375;
        var s = ValidStyle(style) ? style : "Cubic";
        double In(double t) => s switch
        {
            "Linear" => t, "Sine" => 1 - Math.Cos(t * Math.PI / 2), "Quad" => t * t,
            "Cubic" => t * t * t, "Quart" => t * t * t * t, "Quint" => t * t * t * t * t,
            "Exponential" => t <= 0 ? 0 : Math.Pow(2, 10 * t - 10),
            "Circular" => 1 - Math.Sqrt(Math.Max(0, 1 - t * t)),
            "Back" => 2.70158 * t * t * t - 1.70158 * t * t,
            "Bounce" => 1 - BounceOut(1 - t),
            "Elastic" => t <= 0 || t >= 1 ? t : -Math.Pow(2, 10 * t - 10) * Math.Sin((t * 10 - 10.75) * (2 * Math.PI / 3)),
            _ => t
        };
        var result = direction switch { "In" => In(x), "InOut" => x < .5 ? In(x * 2) / 2 : 1 - In((1 - x) * 2) / 2, _ => 1 - In(1 - x) };
        return double.IsFinite(result) ? result : x;
    }

    public static (double X,double Y) Offset(double progress,int direction,double width,double height,bool vertical,bool incoming)
    {
        var p=double.IsFinite(progress)?progress:0;
        var d=direction==0?1:Math.Sign(direction);
        var distance=(vertical?height:width)*(incoming?1-p:p)*d;
        return vertical?(0,distance):(distance,0);
    }
}

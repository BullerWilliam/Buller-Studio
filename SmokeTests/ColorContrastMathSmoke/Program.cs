using BullerStudio.Services;

static void Near(double a, double b) { if (Math.Abs(a-b)>1e-8) throw new Exception($"{a} != {b}"); }
Near(ColorContrastMath.Luminance(0,0,0),0);
Near(ColorContrastMath.Luminance(1,1,1),1);
Near(ColorContrastMath.Luminance(1,0,0),.2126);
Near(ColorContrastMath.Luminance(0,1,0),.7152);
Near(ColorContrastMath.Luminance(0,0,1),.0722);
Near(ColorContrastMath.Luminance(.5f,.5f,.5f),.21404114);
Near(ColorContrastMath.Luminance(-3,4,0),.7152);
Near(ColorContrastMath.Ratio(0,1),21);
Near(ColorContrastMath.Ratio(1,0),21);
Near(ColorContrastMath.Ratio(.5,.5),1);
if (ColorContrastMath.ExpandHex("#Fa0")!="#FFaa00" || ColorContrastMath.ExpandHex("bE3")!="#bbEE33" ||
    ColorContrastMath.ExpandHex("ABCDEF")!="#ABCDEF" || ColorContrastMath.ExpandHex("#123456")!="#123456")
    throw new Exception("Hex normalization");
Console.WriteLine("COLOR_CONTRAST_MATH_OK");

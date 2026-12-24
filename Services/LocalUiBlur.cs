using BullerStudio.Models;

namespace BullerStudio.Services;

public static class LocalUiBlur
{
    public static bool ValidStrength(string? value)=>value is "Light" or "Medium" or "Heavy";
    public static double Radius(string? strength)=>strength switch {"Light"=>4,"Medium"=>9,_=>16};
    public static void Normalize(SceneNode node)
    {
        if(!ValidStrength(node.UiBlurStrength))node.UiBlurStrength="Heavy";
        if(node.Color is not {Length:7} value||value[0]!='#'||!uint.TryParse(value.AsSpan(1),System.Globalization.NumberStyles.AllowHexSpecifier,System.Globalization.CultureInfo.InvariantCulture,out _))node.Color="#FFFFFF";
        node.Transparency=float.IsFinite(node.Transparency)?Math.Clamp(node.Transparency,0,1):0;
    }
}

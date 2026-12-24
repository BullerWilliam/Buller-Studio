using System.Globalization;

namespace BullerStudio.Models;

public sealed class LocalTerrainAppearanceData
{
    public Dictionary<string,float[]> MaterialColors {get;set;}=new(StringComparer.Ordinal);
    public float[] WaterColor {get;set;}=[.05f,.33f,.36f];
    public float WaterTransparency {get;set;}=.3f;
    public static bool IsTintMaterial(string? material)=>material is not ("Water" or "Air")&&SceneNodeTypes.IsTerrainMaterial(material);
    private static bool ValidColor(float[]? color)=>color is {Length:3}&&color.All(float.IsFinite);
    public void Normalize()
    {
        MaterialColors=(MaterialColors??new()).Where(p=>IsTintMaterial(p.Key)&&ValidColor(p.Value))
            .ToDictionary(p=>p.Key,p=>p.Value.Select(v=>Math.Clamp(v,0,1)).ToArray(),StringComparer.Ordinal);
        WaterColor=ValidColor(WaterColor)?WaterColor.Select(v=>Math.Clamp(v,0,1)).ToArray():[.05f,.33f,.36f];
        WaterTransparency=float.IsFinite(WaterTransparency)?Math.Clamp(WaterTransparency,0,1):.3f;
    }
    public static float[] MaterialColor(SceneNode terrain,string material)
    {
        if(material=="Water")return terrain.LocalTerrainAppearance?.WaterColor.ToArray()??[.05f,.33f,.36f];
        if(terrain.LocalTerrainAppearance?.MaterialColors.TryGetValue(material,out var color)==true&&ValidColor(color))
            return color.ToArray();
        var hex=SceneNodeTypes.TerrainColor(material);
        return Enumerable.Range(0,3).Select(i=>int.Parse(hex.AsSpan(1+i*2,2),NumberStyles.HexNumber,CultureInfo.InvariantCulture)/255f).ToArray();
    }
    public static string ColorFor(SceneNode terrain,string material)
    {
        if(material!="Water"&&terrain.LocalTerrainAppearance?.MaterialColors.ContainsKey(material)!=true)return SceneNodeTypes.TerrainColor(material);
        var color=MaterialColor(terrain,material);
        return $"#{(int)MathF.Round(Math.Clamp(color[0],0,1)*255):X2}{(int)MathF.Round(Math.Clamp(color[1],0,1)*255):X2}{(int)MathF.Round(Math.Clamp(color[2],0,1)*255):X2}";
    }
    public static float TransparencyFor(SceneNode terrain)=>terrain.LocalTerrainAppearance?.WaterTransparency??.3f;
    public static bool CellMatches(SceneNode terrain,SceneNode cell,string material)=>cell.Material==material&&cell.Color==ColorFor(terrain,material)&&
        (material!="Water"||cell.Transparency==TransparencyFor(terrain)&&!cell.CanCollide&&!cell.CanTouch);
    public static void ApplyCellMaterial(SceneNode terrain,SceneNode cell,string material)
    {
        bool wasWater=cell.Material=="Water";
        cell.Material=material;cell.Color=ColorFor(terrain,material);
        if(material=="Water"){cell.Transparency=TransparencyFor(terrain);cell.CanCollide=false;cell.CanTouch=false;}
        else if(wasWater){cell.Transparency=0;cell.CanCollide=true;cell.CanTouch=true;}
    }
    public static void ApplyMaterialAppearance(SceneNode terrain,string material)
    {
        foreach(var cell in terrain.Children.Where(n=>LocalTerrainRegionData.TryCell(n,out _)&&n.Material==material))
            ApplyCellMaterial(terrain,cell,material);
    }
}

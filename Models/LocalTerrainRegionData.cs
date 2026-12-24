using System.Globalization;
using System.Text.Json.Serialization;

namespace BullerStudio.Models;

public sealed class LocalTerrainRegionData
{
    public const int MaxVolume=4096;
    public const int MaxSnapshotVolume=65536;
    public int X {get;set;}
    public int Y {get;set;}
    public int Z {get;set;}
    public Dictionary<int,string> Materials {get;set;}=[];
    [JsonIgnore] public long Volume=>(long)X*Y*Z;
    [JsonIgnore] public bool Valid=>X>=0&&Y>=0&&Z>=0&&X<=MaxVolume&&Y<=MaxVolume&&Z<=MaxVolume&&Volume<=MaxVolume&&
        Materials is not null&&Materials.Count<=Volume&&Materials.All(pair=>pair.Key>=0&&pair.Key<Volume&&pair.Value!="Air"&&SceneNodeTypes.IsTerrainMaterial(pair.Value));
    public int Index(int x,int y,int z)=>(x*Y+y)*Z+z;
    public (int X,int Y,int Z) Coordinates(int index)=>(index/(Y*Z),index/Z%Y,index%Z);
    public bool Contains(int x,int y,int z)=>x>=0&&x<X&&y>=0&&y<Y&&z>=0&&z<Z;
    public static string CellName(int x,int y,int z)=>FormattableString.Invariant($"TerrainCell_{x}_{y}_{z}");
    public static bool TryCell(SceneNode node,out (int X,int Y,int Z) coordinate)
    {
        coordinate=default;
        if(node.Type!="Part"||!node.Name.StartsWith("TerrainCell_",StringComparison.Ordinal))return false;
        var values=node.Name[12..].Split('_');
        if(values.Length!=3||!int.TryParse(values[0],NumberStyles.AllowLeadingSign,CultureInfo.InvariantCulture,out int x)||
            !int.TryParse(values[1],NumberStyles.AllowLeadingSign,CultureInfo.InvariantCulture,out int y)||
            !int.TryParse(values[2],NumberStyles.AllowLeadingSign,CultureInfo.InvariantCulture,out int z)||
            node.Name!=CellName(x,y,z))return false;
        coordinate=(x,y,z);return true;
    }
}

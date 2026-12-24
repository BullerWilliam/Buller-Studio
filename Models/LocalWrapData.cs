namespace BullerStudio.Models;

public sealed class LocalWrapData
{
    public static readonly string[] AutoSkins=["Disabled","EnabledPreserve","EnabledOverride"];
    public static readonly string[] Frames=["CageOrigin","ImportOrigin","ReferenceOrigin","BindOffset"];
    public static readonly string[] WorldFrames=["CageOriginWorld","ImportOriginWorld","ReferenceOriginWorld"];
    public static readonly string[] UriFields=["CageMeshId","CageMeshContent","ReferenceMeshId","ReferenceMeshContent","NonUniformScaleContent","UniformScaleContent","RotateUniformScaleContent"];
    private static readonly string[] Common=["CageMeshId","CageMeshContent","CageOrigin","CageOriginWorld","ImportOrigin","ImportOriginWorld"];
    public Dictionary<string,string> Uris { get; set; }=new(StringComparer.Ordinal);
    public Dictionary<string,float[]> LocalFrames { get; set; }=new(StringComparer.Ordinal);
    public string AutoSkin { get; set; }="Disabled";
    public bool Enabled { get; set; }=true;
    public int Order { get; set; }
    public float TargetShaping { get; set; }
    public float Puffiness { get; set; }
    public float Stiffness { get; set; }
    public static bool IsWrap(SceneNode? node)=>node?.Type is "WrapLayer" or "WrapTarget";
    public static bool CanParent(SceneNode source,string? parentType)=>IsWrap(source)&&parentType=="MeshPart"&&source.Children.Count==0;
    public static string[] Properties(SceneNode node)=>node.Type=="WrapLayer"
        ? [..Common,"AutoSkin","BindOffset","Enabled","Order","Puffiness","ReferenceMeshId","ReferenceMeshContent","ReferenceOrigin","ReferenceOriginWorld","NonUniformScaleContent","UniformScaleContent","RotateUniformScaleContent","TargetShaping"]
        : [..Common,"Stiffness"];
    public static string UriKey(string property)=>property switch {"CageMeshContent"=>"CageMeshId","ReferenceMeshContent"=>"ReferenceMeshId",_=>property};
    public string GetUri(string property)=>Uris.GetValueOrDefault(UriKey(property),string.Empty);
    public void SetUri(string property,string value)=>Uris[UriKey(property)]=value;
    public float[] Frame(string name)=>LocalFrames.TryGetValue(name,out var frame)?[..frame]:SceneNode.IdentityCFrame();
    public void SetFrame(string name,float[] value)=>LocalFrames[name]=[..value];
    public double Number(string name)=>name switch {"Order"=>Order,"TargetShaping"=>TargetShaping,"Puffiness"=>Puffiness,"Stiffness"=>Stiffness,_=>0};
    public bool TrySetNumber(string name,double value)
    {
        if(!double.IsFinite(value)||Math.Abs(value)>float.MaxValue)return false;
        switch(name)
        {
            case "Order" when value>=int.MinValue&&value<=int.MaxValue&&Math.Truncate(value)==value:Order=(int)value;return true;
            case "TargetShaping":TargetShaping=(float)Math.Clamp(value,0,1);return true;
            case "Puffiness":Puffiness=(float)value;return true;
            case "Stiffness":Stiffness=(float)value;return true;
            default:return false;
        }
    }
}

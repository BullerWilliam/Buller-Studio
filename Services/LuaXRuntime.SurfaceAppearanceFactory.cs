using System.IO;
using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private static readonly string[] LocalSurfaceFactoryKeys=["ColorMap","NormalMap","MetalnessMap","RoughnessMap","EmissiveMask"];
    private static readonly string[] LockedSurfaceFactoryProperties=
        ["ColorMap","ColorMapContent","NormalMap","NormalMapContent","MetalnessMap","MetalnessMapContent","RoughnessMap","RoughnessMapContent","EmissiveMaskContent"];

    private void InstallLocalSurfaceAppearanceFactory(Table service)
    {
        service.Set("CreateSurfaceAppearanceAsync",DynValue.NewCallback((_,args)=>
        {
            var i=GetServiceMethodArgumentIndex(service,args);
            if(args.Count!=i+1||args[i].Type!=DataType.Table||runtimeTypeTags.TryGetValue(args[i].Table,out var ignoredTag))
                throw new ScriptRuntimeException("CreateSurfaceAppearanceAsync expects a local Content map dictionary.");
            var maps=args[i].Table;
            if(maps.Pairs.Take(6).Any(p=>p.Key.Type!=DataType.String||!LocalSurfaceFactoryKeys.Contains(p.Key.String,StringComparer.Ordinal)))
                throw new ScriptRuntimeException("Unknown local surface map key.");
            var paths=new Dictionary<string,string>(StringComparer.Ordinal);
            foreach(var key in LocalSurfaceFactoryKeys)
                paths[key]=ReadLocalSurfaceFactoryPath(maps.Get(key));
            var node=new SceneNode{Type="SurfaceAppearance",Name="SurfaceAppearance",SurfaceAppearanceFactoryMapsLocked=true,
                SurfaceAppearanceColorMap=paths["ColorMap"],SurfaceAppearanceNormalMap=paths["NormalMap"],
                SurfaceAppearanceMetalnessMap=paths["MetalnessMap"],SurfaceAppearanceRoughnessMap=paths["RoughnessMap"],
                SurfaceAppearanceEmissiveMask=paths["EmissiveMask"]};
            createdNodes[node.Id]=node;
            var instance=CreateInstance(node);
            instances[node.Id]=instance;
            return DynValue.NewTable(instance);
        }));
    }

    private string ReadLocalSurfaceFactoryPath(DynValue value)
    {
        if(value.IsNil())return string.Empty;
        if(value.Type!=DataType.Table||!uriContents.TryGetValue(value.Table,out var content))
            throw new ScriptRuntimeException("Local surface maps require registered PNG URI Content; live or opaque maps are unsupported.");
        if(content.Uri.Length==0)return string.Empty;
        try
        {
            LocalPngImageContent.ReadRegistered(project,content.Uri);
            var requested="assets/"+Uri.UnescapeDataString(content.Uri["rbxasset://assets/".Length..]);
            var asset=project.Assets.FirstOrDefault(a=>string.Equals(a.RelativePath.Replace('\\','/'),requested,StringComparison.OrdinalIgnoreCase));
            var canonical=asset?.RelativePath.Replace('\\','/')??throw new InvalidDataException("Local map asset was removed.");
            return canonical.StartsWith("assets/",StringComparison.OrdinalIgnoreCase)?canonical[7..]:canonical;
        }
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or InvalidDataException or ArgumentException or FormatException or NotSupportedException)
        {
            throw new ScriptRuntimeException("The surface map must be a valid registered local PNG asset.");
        }
    }

    private static bool IsLockedSurfaceFactoryMap(SceneNode node,string name)=>node.SurfaceAppearanceFactoryMapsLocked&&
        SceneNodeTypes.IsSurfaceAppearance(node)&&LockedSurfaceFactoryProperties.Contains(name,StringComparer.OrdinalIgnoreCase);

    private DynValue ReadLockedSurfaceFactoryMap(SceneNode node,string property)
    {
        var path=property.ToLowerInvariant() switch
        {
            "colormap" or "colormapcontent"=>node.SurfaceAppearanceColorMap,
            "normalmap" or "normalmapcontent"=>node.SurfaceAppearanceNormalMap,
            "metalnessmap" or "metalnessmapcontent"=>node.SurfaceAppearanceMetalnessMap,
            "roughnessmap" or "roughnessmapcontent"=>node.SurfaceAppearanceRoughnessMap,
            "emissivemaskcontent"=>node.SurfaceAppearanceEmissiveMask,
            _=>string.Empty
        };
        path=path.Replace('\\','/');
        if(path.StartsWith("assets/",StringComparison.OrdinalIgnoreCase))path=path[7..];
        var uri=path.Length==0?string.Empty:"rbxasset://assets/"+string.Join('/',path.Split('/').Select(Uri.EscapeDataString));
        return property.EndsWith("Content",StringComparison.OrdinalIgnoreCase)?MakeUriContent(uri):DynValue.NewString(uri);
    }

    private static void ClearRawLockedSurfaceFactoryMaps(Table instance)
    {
        foreach(var name in LockedSurfaceFactoryProperties)
            if(!instance.Get(name).IsNil())instance.Set(name,DynValue.Nil);
    }
}

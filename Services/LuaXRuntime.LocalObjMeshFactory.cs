using System.IO;
using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private static readonly string[] LocalObjFactoryProperties=["Asset","MeshId","MeshContent","MeshSize","CollisionFidelity","RenderFidelity","FluidFidelity"];

    private void InstallLocalMeshFactoryEnums(Table enums)
    {
        foreach(var (name,values) in new (string,string[])[]
        {
            ("CollisionFidelity",["Default","Hull","Box","PreciseConvexDecomposition","Tunable"]),
            ("RenderFidelity",["Automatic","Precise","Performance"]),
            ("FluidFidelity",["Automatic","UseCollisionGeometry","UsePreciseGeometry"])
        })
        {
            var items=new Table(script);
            foreach(var value in values)items.Set(value,DynValue.NewString(value));
            items.ReadOnly=true;enums.Set(name,DynValue.NewTable(items));
        }
    }

    private void InstallLocalObjMeshFactory(Table service)
    {
        service.Set("CreateMeshPartAsync",DynValue.NewCallback((_,args)=>
        {
            var i=GetServiceMethodArgumentIndex(service,args);
            if(args.Count<i+1||args.Count>i+2||args[i].Type!=DataType.Table||!uriContents.TryGetValue(args[i].Table,out var content))
                throw new ScriptRuntimeException("MeshPart creation requires registered local OBJ URI Content.");
            string render="Automatic";
            if(args.Count==i+2&&!args[i+1].IsNil())
            {
                if(args[i+1].Type!=DataType.Table||runtimeTypeTags.TryGetValue(args[i+1].Table,out var ignoredTag))
                    throw new ScriptRuntimeException("Expected a mesh fidelity options dictionary.");
                foreach(var pair in args[i+1].Table.Pairs)
                {
                    if(pair.Key.Type!=DataType.String||pair.Value.Type!=DataType.String)throw new ScriptRuntimeException("Invalid mesh fidelity option.");
                    if(pair.Key.String=="CollisionFidelity"&&pair.Value.String=="Box")continue;
                    if(pair.Key.String=="FluidFidelity"&&pair.Value.String=="Automatic")continue;
                    if(pair.Key.String=="RenderFidelity"&&pair.Value.String is ("Automatic" or "Precise")){render=pair.Value.String;continue;}
                    throw new ScriptRuntimeException("Unsupported local mesh fidelity option.");
                }
            }
            LocalObjMeshFactory.Mesh mesh;
            try{mesh=LocalObjMeshFactory.ReadRegistered(project,content.Uri);}
            catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or InvalidDataException or ArgumentException or FormatException or NotSupportedException)
            {throw new ScriptRuntimeException("Unable to load the registered local OBJ geometry.");}
            var size=new[]{mesh.Size.X,mesh.Size.Y,mesh.Size.Z};
            var node=new SceneNode{Type="MeshPart",Name="MeshPart",Asset=mesh.Path,
                Size=size.Select(s=>Math.Max(.001f,s)).ToArray(),LocalObjFactory=new LocalObjFactoryData{MeshSize=size,RenderFidelity=render}};
            createdNodes[node.Id]=node;
            var instance=CreateInstance(node);instances[node.Id]=instance;
            return DynValue.NewTable(instance);
        }));
    }

    private static bool IsLocalObjFactoryProperty(SceneNode node,string name)=>node.Type=="MeshPart"&&node.LocalObjFactory is not null&&
        LocalObjFactoryProperties.Contains(name,StringComparer.OrdinalIgnoreCase);

    private DynValue GetLocalObjFactoryProperty(SceneNode node,string property)=>property.ToLowerInvariant() switch
    {
        "asset"=>DynValue.NewString(node.Asset),
        "meshid"=>DynValue.NewString(LocalObjMeshFactory.AssetUri(node.Asset)),
        "meshcontent"=>MakeUriContent(LocalObjMeshFactory.AssetUri(node.Asset)),
        "meshsize"=>VectorValue(node.LocalObjFactory!.MeshSize),
        "collisionfidelity"=>DynValue.NewString("Box"),
        "renderfidelity"=>DynValue.NewString(node.LocalObjFactory!.RenderFidelity),
        "fluidfidelity"=>DynValue.NewString("Automatic"),
        _=>DynValue.Nil
    };

    private static void ClearRawLocalObjFactoryProperties(Table instance)
    {
        foreach(var name in LocalObjFactoryProperties)
            if(!instance.Get(name).IsNil())instance.Set(name,DynValue.Nil);
    }
}

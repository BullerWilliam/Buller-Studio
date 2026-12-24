using System.IO;
using System.Numerics;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private void InstallLocalEditableMeshCopyFactory(Table service)
    {
        service.Set("CreateEditableMeshAsync",DynValue.NewCallback((_,args)=>
        {
            var i=GetServiceMethodArgumentIndex(service,args);
            if(args.Count<i+1||args.Count>i+2||args[i].Type!=DataType.Table||!IsTypedValue(args[i],"Content"))
                throw new ScriptRuntimeException("CreateEditableMeshAsync expects local mesh Content.");
            bool fixedSize=true;
            if(args.Count==i+2&&!args[i+1].IsNil())
            {
                var options=args[i+1];
                if(options.Type!=DataType.Table||runtimeTypeTags.TryGetValue(options.Table,out var ignoredTag)||
                   options.Table.Pairs.Any(pair=>pair.Key.Type!=DataType.String||pair.Key.String!="FixedSize"||pair.Value.Type!=DataType.Boolean))
                    throw new ScriptRuntimeException("CreateEditableMeshAsync supports only the boolean FixedSize option.");
                var value=options.Table.Get("FixedSize");if(!value.IsNil())fixedSize=value.Boolean;
            }
            var content=args[i].Table;
            if(objectContents.TryGetValue(content,out var mesh)&&localEditableMeshes.TryGetValue(mesh,out var source))
            {
                if(source.Destroyed)throw new ScriptRuntimeException("EditableMesh source has been destroyed.");
                var ids=source.Vertices.Keys.Order().ToArray();
                var indices=ids.Select((id,index)=>(id,index)).ToDictionary(pair=>pair.id,pair=>pair.index);
                var points=ids.Select(id=>source.Vertices[id]).ToArray();
                var triangles=source.Faces.OrderBy(pair=>pair.Key).Select(pair=>new LocalObjMeshFactory.IndexedTriangle(indices[pair.Value.A],indices[pair.Value.B],indices[pair.Value.C])).ToArray();
                return AllocateLocalEditableMeshSnapshot(points,triangles,fixedSize);
            }
            if(uriContents.TryGetValue(content,out var uri)&&uri.Uri.StartsWith("rbxasset://assets/",StringComparison.OrdinalIgnoreCase))
            {
                LocalObjMeshFactory.Mesh parsed;
                try { parsed=LocalObjMeshFactory.ReadRegistered(project,uri.Uri); }
                catch(Exception error) when(error is IOException or InvalidDataException or UnauthorizedAccessException or ArgumentException or FormatException or NotSupportedException)
                { throw new ScriptRuntimeException("Unable to load the registered local OBJ mesh asset."); }
                return AllocateLocalEditableMeshSnapshot(parsed.SourceVertices,parsed.SourceTriangles,fixedSize);
            }
            throw new ScriptRuntimeException("CreateEditableMeshAsync supports a live local EditableMesh or registered OBJ Content.");
        }));
    }

    private DynValue AllocateLocalEditableMeshSnapshot(Vector3[] points,LocalObjMeshFactory.IndexedTriangle[] triangles,bool fixedSize)
    {
        if(points.Length>LocalEditableMeshElementLimit||triangles.Length>LocalEditableMeshElementLimit)
            throw new ScriptRuntimeException("Source geometry exceeds the local EditableMesh per-mesh limit.");
        int count=points.Length+triangles.Length;
        PruneLocalEditableMeshes();
        if(localEditableMeshBudget.Count>=LocalEditableMeshHandleLimit||LocalEditableMeshElements()+count>LocalEditableMeshTotalElements||nextLocalEditableMeshId>LocalEditableMeshMaxId-count)
            return DynValue.Nil;
        foreach(var point in points)
            if(!float.IsFinite(point.X)||!float.IsFinite(point.Y)||!float.IsFinite(point.Z)||Math.Abs(point.X)>1_000_000||Math.Abs(point.Y)>1_000_000||Math.Abs(point.Z)>1_000_000)
                throw new ScriptRuntimeException("Invalid local EditableMesh source coordinate.");
        foreach(var triangle in triangles)
        {
            if(triangle.A<0||triangle.B<0||triangle.C<0||triangle.A>=points.Length||triangle.B>=points.Length||triangle.C>=points.Length)
                throw new ScriptRuntimeException("Invalid local EditableMesh source topology.");
            ValidateLocalMeshTriangle(points[triangle.A],points[triangle.B],points[triangle.C]);
        }
        var state=new LocalEditableMesh(fixedSize);
        var ids=new long[points.Length];
        var last=nextLocalEditableMeshId;
        for(int i=0;i<points.Length;i++) { ids[i]=++last;state.Vertices.Add(ids[i],points[i]); }
        foreach(var triangle in triangles)state.Faces.Add(++last,new(ids[triangle.A],ids[triangle.B],ids[triangle.C]));
        nextLocalEditableMeshId=last;
        return DynValue.NewTable(CreateLocalEditableMesh(state));
    }
}

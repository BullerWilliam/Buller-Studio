using System.Numerics;
using System.Runtime.CompilerServices;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private sealed record LocalMeshGeometrySnapshot(Vector3[] Points,LocalObjMeshFactory.IndexedTriangle[] Triangles);
    private sealed class LocalOpaqueMesh(LocalMeshGeometrySnapshot geometry)
    {
        public LocalMeshGeometrySnapshot? Geometry {get;set;}=geometry;
    }
    private const int LocalOpaqueMeshLimit=128,LocalOpaqueMeshElementLimit=32768;
    private readonly ConditionalWeakTable<Table,LocalOpaqueMesh> opaqueMeshContents=new();
    private readonly List<LocalOpaqueMesh> opaqueMeshStorage=[];
    private int localOpaqueMeshElements;

    private static LocalMeshGeometrySnapshot CaptureLocalMeshGeometry(LocalEditableMesh source)
    {
        if(source.Destroyed)throw new ScriptRuntimeException("EditableMesh source has been destroyed.");
        var ids=source.Vertices.Keys.Order().ToArray();
        var indices=ids.Select((id,index)=>(id,index)).ToDictionary(pair=>pair.id,pair=>pair.index);
        var points=ids.Select(id=>source.Vertices[id]).ToArray();
        var triangles=source.Faces.OrderBy(pair=>pair.Key).Select(pair=>new LocalObjMeshFactory.IndexedTriangle(
            indices[pair.Value.A],indices[pair.Value.B],indices[pair.Value.C])).ToArray();
        return new(points,triangles);
    }
    private DynValue CreateLocalOpaqueMesh(LocalEditableMesh source)
    {
        if(source.Destroyed)throw new ScriptRuntimeException("EditableMesh source has been destroyed.");
        var count=source.Vertices.Count+source.Faces.Count;
        if(opaqueMeshStorage.Count>=LocalOpaqueMeshLimit||localOpaqueMeshElements+count>LocalOpaqueMeshElementLimit)
            return DynValue.NewTuple(DynValue.NewString("StorageLimitExceeded"),MakeUriContent(string.Empty));
        var snapshot=new LocalOpaqueMesh(CaptureLocalMeshGeometry(source));
        var handle=NewContentHandle();
        opaqueMeshContents.Add(handle,snapshot);
        opaqueMeshStorage.Add(snapshot);
        localOpaqueMeshElements+=count;
        return DynValue.NewTuple(DynValue.NewString("Success"),DynValue.NewTable(handle));
    }
    private void ClearLocalOpaqueMeshContents()
    {
        foreach(var content in opaqueMeshStorage)content.Geometry=null;
        opaqueMeshStorage.Clear();
        localOpaqueMeshElements=0;
    }
}

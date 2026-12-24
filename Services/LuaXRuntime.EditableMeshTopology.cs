using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private long[] ReadLocalMeshIdArray(DynValue value,int minimum,int maximum)
    {
        if(value.Type!=DataType.Table||runtimeTypeTags.TryGetValue(value.Table,out _))
            throw new ScriptRuntimeException("EditableMesh expects a dense array of element IDs.");
        var pairs=value.Table.Pairs.Take(maximum+1).ToArray();
        if(pairs.Length<minimum||pairs.Length>maximum||pairs.Any(pair=>pair.Key.Type!=DataType.Number||
           !double.IsFinite(pair.Key.Number)||pair.Key.Number<1||pair.Key.Number>pairs.Length||Math.Truncate(pair.Key.Number)!=pair.Key.Number))
            throw new ScriptRuntimeException("Invalid or oversized EditableMesh element ID array.");
        var result=new long[pairs.Length];
        foreach(var pair in pairs)result[(int)pair.Key.Number-1]=ReadLocalEditableMeshId(pair.Value);
        return result;
    }

    private static void SetLocalEditableMeshFaceVertices(LocalEditableMesh state,long id,long[] vertices)
    {
        LocalMeshTriangle(state,id);
        ValidateLocalMeshTriangle(LocalMeshVertex(state,vertices[0]),LocalMeshVertex(state,vertices[1]),LocalMeshVertex(state,vertices[2]));
        state.Faces[id]=new(vertices[0],vertices[1],vertices[2]);
    }

    private void InstallLocalEditableMeshTopologyEdits(Table mesh,LocalEditableMesh state)
    {
        int Arguments(CallbackArguments args,int count)
        {
            var i=GetServiceMethodArgumentIndex(mesh,args);
            if(args.Count!=i+count)throw new ScriptRuntimeException("Invalid EditableMesh topology arguments.");
            if(state.Destroyed)throw new ScriptRuntimeException("EditableMesh has been destroyed.");
            return i;
        }
        mesh.Set("SetFaceVertices",DynValue.NewCallback((_,args)=>
        {
            var i=Arguments(args,2);RequireMutableMeshTopology(state);
            var id=ReadLocalEditableMeshId(args[i]);
            var vertices=ReadLocalMeshIdArray(args[i+1],3,3);
            SetLocalEditableMeshFaceVertices(state,id,vertices);
            return DynValue.Nil;
        }));
        mesh.Set("BatchRemove",DynValue.NewCallback((_,args)=>
        {
            var i=Arguments(args,1);RequireMutableMeshTopology(state);
            var faces=ReadLocalMeshIdArray(args[i],0,LocalEditableMeshTotalElements).Distinct().ToArray();
            foreach(var face in faces)LocalMeshTriangle(state,face);
            foreach(var face in faces)state.Faces.Remove(face);
            return DynValue.Nil;
        }));
        mesh.Set("GetVertexFaces",DynValue.NewCallback((_,args)=>
        {
            var i=Arguments(args,1);var vertex=ReadLocalEditableMeshId(args[i]);LocalMeshVertex(state,vertex);
            return LocalMeshIdArray(state.Faces.Where(pair=>pair.Value.Contains(vertex)).Select(pair=>pair.Key).Order());
        }));
    }
}

using System.Numerics;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private const int LocalMeshBatchResultLimit=65536;

    private void InstallLocalMeshBatchEnums(Table enums)
    {
        var attributes=new Table(script);
        foreach(var name in new[]{"Vertex","Normal","Color","UV","Face"})attributes.Set(name,DynValue.NewString(name));
        attributes.ReadOnly=true;
        enums.Set("MeshAttribute",DynValue.NewTable(attributes));
    }

    private DynValue[] ReadLocalMeshBatchArray(DynValue value)
    {
        if(value.Type!=DataType.Table||runtimeTypeTags.TryGetValue(value.Table,out _))
            throw new ScriptRuntimeException("EditableMesh expects a dense batch array.");
        var pairs=value.Table.Pairs.Take(LocalEditableMeshTotalElements+1).ToArray();
        if(pairs.Length>LocalEditableMeshTotalElements||pairs.Any(pair=>pair.Key.Type!=DataType.Number||
           !double.IsFinite(pair.Key.Number)||pair.Key.Number<1||pair.Key.Number>pairs.Length||Math.Truncate(pair.Key.Number)!=pair.Key.Number))
            throw new ScriptRuntimeException("Invalid or oversized EditableMesh batch array.");
        var result=new DynValue[pairs.Length];
        foreach(var pair in pairs)result[(int)pair.Key.Number-1]=pair.Value;
        return result;
    }

    private static void SetLocalEditableMeshVertexPosition(LocalEditableMesh state,long id,Vector3 position)
    {
        var old=LocalMeshVertex(state,id);
        if(old==position)return;
        Vector3 Position(long vertex)=>vertex==id?position:LocalMeshVertex(state,vertex);
        foreach(var face in state.Faces.Values.Where(face=>face.Contains(id)))
            ValidateLocalMeshTriangle(Position(face.A),Position(face.B),Position(face.C));
        state.Vertices[id]=position;
    }

    private void InstallLocalEditableMeshBatchMethods(Table mesh,LocalEditableMesh state)
    {
        InstallLocalEditableMeshBatchCreation(mesh,state);
        int Arguments(CallbackArguments args,int count)
        {
            var i=GetServiceMethodArgumentIndex(mesh,args);
            if(args.Count!=i+count)throw new ScriptRuntimeException("Invalid EditableMesh batch arguments.");
            if(state.Destroyed)throw new ScriptRuntimeException("EditableMesh has been destroyed.");
            return i;
        }
        mesh.Set("BatchGetValues",DynValue.NewCallback((_,args)=>
        {
            var i=Arguments(args,1);
            var ids=ReadLocalMeshBatchArray(args[i]);
            var points=ids.Select(value=>LocalMeshVertex(state,ReadLocalEditableMeshId(value))).ToArray();
            var result=new Table(script);
            for(int j=0;j<points.Length;j++)result.Set(j+1,VectorValue(VectorArray(points[j])));
            return DynValue.NewTuple(DynValue.NewTable(result),DynValue.Nil);
        }));
        mesh.Set("BatchSetValues",DynValue.NewCallback((_,args)=>
        {
            var i=Arguments(args,2);
            var ids=ReadLocalMeshBatchArray(args[i]);var values=ReadLocalMeshBatchArray(args[i+1]);
            if(ids.Length!=values.Length)throw new ScriptRuntimeException("EditableMesh batch arrays must have matching lengths.");
            var points=values.Select(ReadLocalEditableMeshPoint).ToArray();
            for(int j=0;j<ids.Length;j++)SetLocalEditableMeshVertexPosition(state,ReadLocalEditableMeshId(ids[j]),points[j]);
            return DynValue.Nil;
        }));
        mesh.Set("BatchSetFaceAttributes",DynValue.NewCallback((_,args)=>
        {
            var i=Arguments(args,2);RequireMutableMeshTopology(state);
            var ids=ReadLocalMeshBatchArray(args[i]);var rows=ReadLocalMeshBatchArray(args[i+1]);
            if(ids.Length!=rows.Length)throw new ScriptRuntimeException("EditableMesh face and attribute arrays must have matching lengths.");
            var vertices=rows.Select(row=>ReadLocalMeshIdArray(row,3,3)).ToArray();
            for(int j=0;j<ids.Length;j++)SetLocalEditableMeshFaceVertices(state,ReadLocalEditableMeshId(ids[j]),vertices[j]);
            return DynValue.Nil;
        }));
        mesh.Set("BatchGetFaceAttributes",DynValue.NewCallback((_,args)=>
        {
            var i=Arguments(args,2);
            if(args[i].Type!=DataType.String||args[i].String!="Vertex")throw new ScriptRuntimeException("Local mesh face attribute queries support only MeshAttribute.Vertex.");
            var faces=ReadLocalMeshBatchArray(args[i+1]).Select(value=>LocalMeshTriangle(state,ReadLocalEditableMeshId(value))).ToArray();
            var result=new Table(script);
            for(int j=0;j<faces.Length;j++)result.Set(j+1,LocalMeshIdArray(faces[j].Vertices));
            return DynValue.NewTable(result);
        }));
        mesh.Set("BatchGetVertexAttributes",DynValue.NewCallback((_,args)=>
        {
            var i=Arguments(args,2);
            if(args[i].Type!=DataType.String||args[i].String!="Face")throw new ScriptRuntimeException("Local mesh vertex attribute queries support only MeshAttribute.Face.");
            var ids=ReadLocalMeshBatchArray(args[i+1]).Select(ReadLocalEditableMeshId).ToArray();
            var facesByVertex=new Dictionary<long,List<long>>();
            foreach(var id in ids){LocalMeshVertex(state,id);facesByVertex.TryAdd(id,[]);}
            foreach(var (id,face) in state.Faces.OrderBy(pair=>pair.Key))
                foreach(var vertex in face.Vertices)
                    if(facesByVertex.TryGetValue(vertex,out var faces))faces.Add(id);
            if(ids.Sum(id=>facesByVertex[id].Count)>LocalMeshBatchResultLimit)
                throw new ScriptRuntimeException("Local EditableMesh batch result limit exceeded.");
            var result=new Table(script);
            for(int j=0;j<ids.Length;j++)result.Set(j+1,LocalMeshIdArray(facesByVertex[ids[j]]));
            return DynValue.NewTable(result);
        }));
    }
}

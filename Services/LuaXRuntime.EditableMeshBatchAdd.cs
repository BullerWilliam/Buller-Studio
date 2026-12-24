using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private void CheckLocalMeshBatchCreationCapacity(LocalEditableMesh state,int count,bool faces)
    {
        PruneLocalEditableMeshes();
        if(count>LocalEditableMeshElementLimit-(faces?state.Faces.Count:state.Vertices.Count)||
           count>LocalEditableMeshTotalElements-LocalEditableMeshElements()||nextLocalEditableMeshId>LocalEditableMeshMaxId-count)
            throw new ScriptRuntimeException("Local EditableMesh batch geometry limit reached.");
    }

    private void InstallLocalEditableMeshBatchCreation(Table mesh,LocalEditableMesh state)
    {
        mesh.Set("AddFace",mesh.Get("AddTriangle"));
        mesh.Set("BatchAdd",DynValue.NewCallback((_,args)=>
        {
            var i=GetServiceMethodArgumentIndex(mesh,args);
            if(args.Count!=i+2||args[i].Type!=DataType.String||args[i].String is not ("Vertex" or "Face"))
                throw new ScriptRuntimeException("Local EditableMesh BatchAdd supports MeshAttribute.Vertex or MeshAttribute.Face.");
            if(state.Destroyed)throw new ScriptRuntimeException("EditableMesh has been destroyed.");
            RequireMutableMeshTopology(state);
            var values=ReadLocalMeshBatchArray(args[i+1]);
            bool faces=args[i].String=="Face";
            CheckLocalMeshBatchCreationCapacity(state,values.Length,faces);
            var ids=new long[values.Length];
            if(!faces)
            {
                var positions=values.Select(ReadLocalEditableMeshPoint).ToArray();
                for(int j=0;j<positions.Length;j++)
                {
                    var id=++nextLocalEditableMeshId;
                    state.Vertices.Add(id,positions[j]);ids[j]=id;
                }
            }
            else
            {
                var triangles=values.Select(value=>ReadLocalMeshIdArray(value,3,3)).ToArray();
                for(int j=0;j<triangles.Length;j++)
                {
                    var triangle=triangles[j];var a=triangle[0];var b=triangle[1];var c=triangle[2];
                    ValidateLocalMeshTriangle(LocalMeshVertex(state,a),LocalMeshVertex(state,b),LocalMeshVertex(state,c));
                    var id=++nextLocalEditableMeshId;
                    state.Faces.Add(id,new(a,b,c));ids[j]=id;
                }
            }
            return LocalMeshIdArray(ids);
        }));
    }
}

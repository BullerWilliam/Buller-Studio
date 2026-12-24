using System.Numerics;
using System.Runtime.CompilerServices;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private const int LocalEditableMeshHandleLimit=32,LocalEditableMeshElementLimit=4096,LocalEditableMeshTotalElements=8192;
    private const long LocalEditableMeshMaxId=9007199254740991L;
    private sealed record LocalMeshFace(long A,long B,long C)
    {
        public long[] Vertices=>[A,B,C];
        public bool Contains(long vertex)=>A==vertex||B==vertex||C==vertex;
    }
    private sealed class LocalEditableMesh(bool fixedSize)
    {
        public bool FixedSize {get;}=fixedSize;
        public Dictionary<long,Vector3> Vertices {get;private set;}=[];
        public Dictionary<long,LocalMeshFace> Faces {get;private set;}=[];
        public bool Destroyed {get;private set;}
        public void Clear(){Vertices=[];Faces=[];}
        public void Destroy(){Clear();Destroyed=true;}
    }
    private readonly ConditionalWeakTable<Table,LocalEditableMesh> localEditableMeshes=new();
    private readonly List<WeakReference<LocalEditableMesh>> localEditableMeshBudget=[];
    private long nextLocalEditableMeshId;

    private void PruneLocalEditableMeshes()=>localEditableMeshBudget.RemoveAll(r=>!r.TryGetTarget(out var state)||state.Destroyed);
    private void DestroyLocalEditableMeshes()
    {
        foreach(var reference in localEditableMeshBudget)if(reference.TryGetTarget(out var state))state.Destroy();
        localEditableMeshBudget.Clear();
    }
    private long AllocateLocalEditableMeshElement(LocalEditableMesh state,bool face)
    {
        PruneLocalEditableMeshes();
        if(LocalEditableMeshElements()>=LocalEditableMeshTotalElements||(face?state.Faces.Count:state.Vertices.Count)>=LocalEditableMeshElementLimit||nextLocalEditableMeshId>=LocalEditableMeshMaxId)
            throw new ScriptRuntimeException("Local EditableMesh geometry limit reached.");
        return ++nextLocalEditableMeshId;
    }
    private int LocalEditableMeshElements()
    {
        int total=0;
        foreach(var reference in localEditableMeshBudget)
            if(reference.TryGetTarget(out var current)&&!current.Destroyed)total+=current.Vertices.Count+current.Faces.Count;
        return total;
    }
    private static void RequireMutableMeshTopology(LocalEditableMesh mesh)
    {
        if(mesh.FixedSize)throw new ScriptRuntimeException("Cannot change the topology of a fixed-size EditableMesh.");
    }
    private Vector3 ReadLocalEditableMeshPoint(DynValue value)
    {
        if(!TryReadVector3(value,out var point)||Math.Abs(point.X)>1_000_000||Math.Abs(point.Y)>1_000_000||Math.Abs(point.Z)>1_000_000)
            throw new ScriptRuntimeException("EditableMesh expects a finite bounded Vector3.");
        return point;
    }
    private static long ReadLocalEditableMeshId(DynValue value)
    {
        if(value.Type!=DataType.Number||!double.IsFinite(value.Number)||value.Number<1||value.Number>LocalEditableMeshMaxId||Math.Truncate(value.Number)!=value.Number)
            throw new ScriptRuntimeException("Expected a valid EditableMesh element ID.");
        return (long)value.Number;
    }
    private static Vector3 LocalMeshVertex(LocalEditableMesh mesh,long id)=>mesh.Vertices.TryGetValue(id,out var point)?point:throw new ScriptRuntimeException("Unknown local EditableMesh vertex ID.");
    private static LocalMeshFace LocalMeshTriangle(LocalEditableMesh mesh,long id)=>mesh.Faces.TryGetValue(id,out var face)?face:throw new ScriptRuntimeException("Unknown local EditableMesh face ID.");
    private static void ValidateLocalMeshTriangle(Vector3 a,Vector3 b,Vector3 c)
    {
        var areaSquared=Vector3.Cross(b-a,c-a).LengthSquared();
        if(!float.IsFinite(areaSquared)||areaSquared<=0)throw new ScriptRuntimeException("Degenerate local EditableMesh triangle.");
    }
    private DynValue LocalMeshIdArray(IEnumerable<long> values)
    {
        var table=new Table(script);int i=1;
        foreach(var id in values)table.Set(i++,DynValue.NewNumber(id));
        return DynValue.NewTable(table);
    }
    private static (Vector3 Min,Vector3 Max) LocalMeshBounds(LocalEditableMesh mesh)
    {
        if(mesh.Vertices.Count==0)return(Vector3.Zero,Vector3.Zero);
        var min=new Vector3(float.MaxValue);var max=new Vector3(float.MinValue);
        foreach(var point in mesh.Vertices.Values){min=Vector3.Min(min,point);max=Vector3.Max(max,point);}
        return(min,max);
    }
    private void InstallLocalEditableMeshFactory(Table service)
    {
        service.Set("CreateEditableMesh",DynValue.NewCallback((_,args)=>
        {
            var i=GetServiceMethodArgumentIndex(service,args);
            if(args.Count>i+1||args.Count==i+1&&!args[i].IsNil()&&(args[i].Type!=DataType.Table||runtimeTypeTags.TryGetValue(args[i].Table,out var ignoredTag)||args[i].Table.Pairs.Any()))
                throw new ScriptRuntimeException("CreateEditableMesh expects no options or an empty options table.");
            PruneLocalEditableMeshes();
            if(localEditableMeshBudget.Count>=LocalEditableMeshHandleLimit)return DynValue.Nil;
            return DynValue.NewTable(CreateLocalEditableMesh());
        }));
        InstallLocalEditableMeshCopyFactory(service);
    }
    private Table CreateLocalEditableMesh(LocalEditableMesh? initial=null)
    {
        var state=initial??new LocalEditableMesh(false);var mesh=new Table(script);
        runtimeTypeTags.Add(mesh,new LuaXTypeTag("EditableMesh"));
        localEditableMeshes.Add(mesh,state);localEditableMeshBudget.Add(new WeakReference<LocalEditableMesh>(state));
        mesh.Set("ClassName",DynValue.NewString("EditableMesh"));
        mesh.Set("FixedSize",DynValue.NewBoolean(state.FixedSize));
        mesh.Set("IsA",DynValue.NewCallback((_,args)=>
        {
            var i=GetServiceMethodArgumentIndex(mesh,args);
            return DynValue.NewBoolean(args.Count==i+1&&args[i].Type==DataType.String&&args[i].String is "Object" or "EditableMesh");
        }));
        int Args(CallbackArguments args,int count,bool allowDestroyed=false)
        {
            var i=GetServiceMethodArgumentIndex(mesh,args);
            if(args.Count!=i+count)throw new ScriptRuntimeException("Invalid EditableMesh arguments.");
            if(state.Destroyed&&!allowDestroyed)throw new ScriptRuntimeException("EditableMesh has been destroyed.");
            return i;
        }
        mesh.Set("Destroy",DynValue.NewCallback((_,args)=>{Args(args,0,true);state.Destroy();return DynValue.Nil;}));
        mesh.Set("Clear",DynValue.NewCallback((_,args)=>{Args(args,0);RequireMutableMeshTopology(state);state.Clear();return DynValue.Nil;}));
        mesh.Set("AddVertex",DynValue.NewCallback((_,args)=>
        {
            var i=Args(args,1);RequireMutableMeshTopology(state);var point=ReadLocalEditableMeshPoint(args[i]);
            var id=AllocateLocalEditableMeshElement(state,false);state.Vertices.Add(id,point);
            return DynValue.NewNumber(id);
        }));
        mesh.Set("AddTriangle",DynValue.NewCallback((_,args)=>
        {
            var i=Args(args,3);RequireMutableMeshTopology(state);var a=ReadLocalEditableMeshId(args[i]);var b=ReadLocalEditableMeshId(args[i+1]);var c=ReadLocalEditableMeshId(args[i+2]);
            ValidateLocalMeshTriangle(LocalMeshVertex(state,a),LocalMeshVertex(state,b),LocalMeshVertex(state,c));
            var id=AllocateLocalEditableMeshElement(state,true);state.Faces.Add(id,new(a,b,c));return DynValue.NewNumber(id);
        }));
        mesh.Set("GetVertices",DynValue.NewCallback((_,args)=>{Args(args,0);return LocalMeshIdArray(state.Vertices.Keys.Order());}));
        mesh.Set("GetFaces",DynValue.NewCallback((_,args)=>{Args(args,0);return LocalMeshIdArray(state.Faces.Keys.Order());}));
        mesh.Set("GetPosition",DynValue.NewCallback((_,args)=>
        {
            var i=Args(args,1);return VectorValue(VectorArray(LocalMeshVertex(state,ReadLocalEditableMeshId(args[i]))));
        }));
        mesh.Set("SetPosition",DynValue.NewCallback((_,args)=>
        {
            var i=Args(args,2);var id=ReadLocalEditableMeshId(args[i]);var old=LocalMeshVertex(state,id);var point=ReadLocalEditableMeshPoint(args[i+1]);
            if(old==point)return DynValue.Nil;
            Vector3 Position(long vertex)=>vertex==id?point:LocalMeshVertex(state,vertex);
            foreach(var face in state.Faces.Values.Where(face=>face.Contains(id)))ValidateLocalMeshTriangle(Position(face.A),Position(face.B),Position(face.C));
            state.Vertices[id]=point;return DynValue.Nil;
        }));
        mesh.Set("GetFaceVertices",DynValue.NewCallback((_,args)=>{var i=Args(args,1);return LocalMeshIdArray(LocalMeshTriangle(state,ReadLocalEditableMeshId(args[i])).Vertices);}));
        InstallLocalEditableMeshTopologyEdits(mesh,state);
        mesh.Set("GetAdjacentFaces",DynValue.NewCallback((_,args)=>
        {
            var i=Args(args,1);var id=ReadLocalEditableMeshId(args[i]);var face=LocalMeshTriangle(state,id);
            return LocalMeshIdArray(state.Faces.Where(pair=>pair.Key!=id&&pair.Value.Vertices.Count(face.Contains)>=2).Select(pair=>pair.Key).Order());
        }));
        mesh.Set("GetAdjacentVertices",DynValue.NewCallback((_,args)=>
        {
            var i=Args(args,1);var id=ReadLocalEditableMeshId(args[i]);LocalMeshVertex(state,id);
            return LocalMeshIdArray(state.Faces.Values.Where(face=>face.Contains(id)).SelectMany(face=>face.Vertices).Where(vertex=>vertex!=id).Distinct().Order());
        }));
        mesh.Set("RemoveFace",DynValue.NewCallback((_,args)=>
        {
            var i=Args(args,1);RequireMutableMeshTopology(state);var id=ReadLocalEditableMeshId(args[i]);LocalMeshTriangle(state,id);state.Faces.Remove(id);return DynValue.Nil;
        }));
        mesh.Set("RemoveUnused",DynValue.NewCallback((_,args)=>
        {
            Args(args,0);RequireMutableMeshTopology(state);var used=state.Faces.Values.SelectMany(face=>face.Vertices).ToHashSet();
            var unused=state.Vertices.Keys.Where(id=>!used.Contains(id)).Order().ToArray();
            foreach(var id in unused)state.Vertices.Remove(id);
            return LocalMeshIdArray(unused);
        }));
        mesh.Set("GetSize",DynValue.NewCallback((_,args)=>{Args(args,0);var (min,max)=LocalMeshBounds(state);return VectorValue(VectorArray(max-min));}));
        mesh.Set("GetCenter",DynValue.NewCallback((_,args)=>{Args(args,0);var (min,max)=LocalMeshBounds(state);return VectorValue(VectorArray((min+max)*.5f));}));
        InstallLocalEditableMeshQueries(mesh,state);
        mesh.ReadOnly=true;return mesh;
    }
}

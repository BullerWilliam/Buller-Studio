using System.Numerics;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private readonly record struct MeshDouble3(double X,double Y,double Z)
    {
        public MeshDouble3(Vector3 v):this(v.X,v.Y,v.Z){}
        public static MeshDouble3 operator +(MeshDouble3 a,MeshDouble3 b)=>new(a.X+b.X,a.Y+b.Y,a.Z+b.Z);
        public static MeshDouble3 operator -(MeshDouble3 a,MeshDouble3 b)=>new(a.X-b.X,a.Y-b.Y,a.Z-b.Z);
        public static MeshDouble3 operator *(MeshDouble3 a,double n)=>new(a.X*n,a.Y*n,a.Z*n);
        public static double Dot(MeshDouble3 a,MeshDouble3 b)=>a.X*b.X+a.Y*b.Y+a.Z*b.Z;
        public static MeshDouble3 Cross(MeshDouble3 a,MeshDouble3 b)=>new(a.Y*b.Z-a.Z*b.Y,a.Z*b.X-a.X*b.Z,a.X*b.Y-a.Y*b.X);
        public double Squared=>Dot(this,this);
        public float[] Components=>[(float)X,(float)Y,(float)Z];
    }
    private readonly record struct MeshSurfaceQuery(long Id,LocalMeshFace Face,MeshDouble3 Point,MeshDouble3 Weights,double Distance);
    private const double MeshQueryTolerance=1e-12;
    private MeshDouble3 ReadLocalMeshQueryVector(DynValue value)
    {
        if(!TryReadVector3(value,out var vector)||Math.Abs(vector.X)>4_000_000||Math.Abs(vector.Y)>4_000_000||Math.Abs(vector.Z)>4_000_000)
            throw new ScriptRuntimeException("EditableMesh query expects a finite bounded Vector3.");
        return new(vector);
    }
    private static MeshDouble3 MeshWeights(double u,double v)
    {
        var a=Math.Max(0,1-u-v);var b=Math.Max(0,u);var c=Math.Max(0,v);var sum=a+b+c;
        return new(a/sum,b/sum,c/sum);
    }
    private static MeshDouble3 WeightedTrianglePoint(MeshDouble3 a,MeshDouble3 b,MeshDouble3 c,MeshDouble3 w)=>a*w.X+b*w.Y+c*w.Z;
    private DynValue MeshQueryResult(MeshSurfaceQuery? value)
    {
        if(value is not {} hit)return DynValue.Nil;
        return DynValue.NewTuple(DynValue.NewNumber(hit.Id),VectorValue(hit.Point.Components),VectorValue(hit.Weights.Components),
            DynValue.NewNumber(hit.Face.A),DynValue.NewNumber(hit.Face.B),DynValue.NewNumber(hit.Face.C));
    }
    private static bool BetterMeshQuery(MeshSurfaceQuery candidate,MeshSurfaceQuery? current)=>
        current is null||candidate.Distance<current.Value.Distance||candidate.Distance==current.Value.Distance&&candidate.Id<current.Value.Id;

    private static MeshSurfaceQuery? RaycastLocalMesh(LocalEditableMesh mesh,MeshDouble3 origin,MeshDouble3 direction)
    {
        if(direction.Squared==0)return null;
        MeshSurfaceQuery? best=null;
        foreach(var (id,face) in mesh.Faces)
        {
            var a=new MeshDouble3(mesh.Vertices[face.A]);var b=new MeshDouble3(mesh.Vertices[face.B]);var c=new MeshDouble3(mesh.Vertices[face.C]);
            var edge1=b-a;var edge2=c-a;var normal=MeshDouble3.Cross(edge1,edge2);
            var p=MeshDouble3.Cross(direction,edge2);var determinant=MeshDouble3.Dot(edge1,p);
            if(Math.Abs(determinant)<=1e-14*Math.Sqrt(normal.Squared*direction.Squared))continue;
            var fromA=origin-a;
            var u=MeshDouble3.Dot(fromA,p)/determinant;
            var q=MeshDouble3.Cross(fromA,edge1);
            var v=MeshDouble3.Dot(direction,q)/determinant;
            var t=MeshDouble3.Dot(edge2,q)/determinant;
            if(u< -MeshQueryTolerance||v< -MeshQueryTolerance||u+v>1+MeshQueryTolerance||t< -MeshQueryTolerance||t>1+MeshQueryTolerance)continue;
            var weights=MeshWeights(u,v);
            var candidate=new MeshSurfaceQuery(id,face,WeightedTrianglePoint(a,b,c,weights),weights,Math.Clamp(t,0,1));
            if(BetterMeshQuery(candidate,best))best=candidate;
        }
        return best;
    }

    private static MeshSurfaceQuery? ClosestLocalMeshSurface(LocalEditableMesh mesh,MeshDouble3 point)
    {
        MeshSurfaceQuery? best=null;
        foreach(var (id,face) in mesh.Faces)
        {
            var a=new MeshDouble3(mesh.Vertices[face.A]);var b=new MeshDouble3(mesh.Vertices[face.B]);var c=new MeshDouble3(mesh.Vertices[face.C]);
            var edge1=b-a;var edge2=c-a;var normal=MeshDouble3.Cross(edge1,edge2);var n2=normal.Squared;
            if(n2<=0)continue;
            var fromA=point-a;
            var projected=fromA-normal*(MeshDouble3.Dot(fromA,normal)/n2);
            var u=MeshDouble3.Dot(MeshDouble3.Cross(projected,edge2),normal)/n2;
            var v=MeshDouble3.Dot(MeshDouble3.Cross(edge1,projected),normal)/n2;
            void Candidate(MeshDouble3 weights)
            {
                var hit=WeightedTrianglePoint(a,b,c,weights);
                var candidate=new MeshSurfaceQuery(id,face,hit,weights,(hit-point).Squared);
                if(BetterMeshQuery(candidate,best))best=candidate;
            }
            if(u>= -MeshQueryTolerance&&v>= -MeshQueryTolerance&&u+v<=1+MeshQueryTolerance)Candidate(MeshWeights(u,v));
            else
            {
                double OnEdge(MeshDouble3 start,MeshDouble3 end)
                {
                    var edge=end-start;return Math.Clamp(MeshDouble3.Dot(point-start,edge)/edge.Squared,0,1);
                }
                var ab=OnEdge(a,b);Candidate(new(1-ab,ab,0));
                var bc=OnEdge(b,c);Candidate(new(0,1-bc,bc));
                var ca=OnEdge(c,a);Candidate(new(ca,0,1-ca));
            }
        }
        return best;
    }

    private void InstallLocalEditableMeshQueries(Table mesh,LocalEditableMesh state)
    {
        int Arguments(CallbackArguments args,int count)
        {
            var i=GetServiceMethodArgumentIndex(mesh,args);
            if(args.Count!=i+count)throw new ScriptRuntimeException("Invalid EditableMesh query arguments.");
            if(state.Destroyed)throw new ScriptRuntimeException("EditableMesh has been destroyed.");
            return i;
        }
        mesh.Set("RaycastLocal",DynValue.NewCallback((_,args)=>
        {
            var i=Arguments(args,2);return MeshQueryResult(RaycastLocalMesh(state,ReadLocalMeshQueryVector(args[i]),ReadLocalMeshQueryVector(args[i+1])));
        }));
        mesh.Set("FindClosestPointOnSurface",DynValue.NewCallback((_,args)=>
        {
            var i=Arguments(args,1);return MeshQueryResult(ClosestLocalMeshSurface(state,ReadLocalMeshQueryVector(args[i])));
        }));
        mesh.Set("FindClosestVertex",DynValue.NewCallback((_,args)=>
        {
            var i=Arguments(args,1);var point=ReadLocalMeshQueryVector(args[i]);long best=0;double distance=double.PositiveInfinity;
            foreach(var (id,vertex) in state.Vertices)
            {
                var squared=(new MeshDouble3(vertex)-point).Squared;
                if(squared<distance||squared==distance&&id<best){best=id;distance=squared;}
            }
            return best==0?DynValue.Nil:DynValue.NewNumber(best);
        }));
        mesh.Set("FindVerticesWithinSphere",DynValue.NewCallback((_,args)=>
        {
            var i=Arguments(args,2);var center=ReadLocalMeshQueryVector(args[i]);
            if(args[i+1].Type!=DataType.Number||!double.IsFinite(args[i+1].Number)||args[i+1].Number<0||args[i+1].Number>10_000_000)
                throw new ScriptRuntimeException("EditableMesh sphere radius must be finite, nonnegative and bounded.");
            var r=args[i+1].Number;
            return LocalMeshIdArray(state.Vertices.Where(pair=>(new MeshDouble3(pair.Value)-center).Squared<=r*r).Select(pair=>pair.Key).Order());
        }));
    }
}

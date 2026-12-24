using System.Globalization;
using System.IO;
using System.Numerics;
using System.Text;
using BullerStudio.Models;

namespace BullerStudio.Services;

public static class LocalObjMeshFactory
{
    private const int MaxFileBytes=2*1024*1024,MaxVertices=65536,MaxTriangles=65536;
    private const string Prefix="rbxasset://assets/";
    public sealed record Triangle(Vector3 A,Vector3 B,Vector3 C);
    public sealed record IndexedTriangle(int A,int B,int C);
    public sealed record Mesh(string Path,Vector3 Size,Triangle[] Triangles,Vector3[] SourceVertices,IndexedTriangle[] SourceTriangles);

    public static string AssetUri(string path)
    {
        path=path.Replace('\\','/');
        if(path.StartsWith("assets/",StringComparison.OrdinalIgnoreCase))path=path[7..];
        return path.Length==0?string.Empty:Prefix+string.Join('/',path.Split('/').Select(Uri.EscapeDataString));
    }

    public static Mesh ReadRegistered(GameProject project,string uri)
    {
        if(!uri.StartsWith(Prefix,StringComparison.OrdinalIgnoreCase)||uri.Length>1024||uri.Contains('?')||uri.Contains('#')||
           string.IsNullOrWhiteSpace(project.ProjectPath))throw new InvalidDataException("A registered local OBJ URI is required.");
        var relative=Uri.UnescapeDataString(uri[Prefix.Length..]);
        if(!relative.EndsWith(".obj",StringComparison.OrdinalIgnoreCase)||relative.Split('/').Any(s=>s.Length==0||s is "." or ".."||
           s.EndsWith(' ')||s.EndsWith('.')||s.Any(c=>char.IsControl(c)||c is ':' or '\\' or '<' or '>' or '|' or '?' or '*' or '"' or '#')))
            throw new InvalidDataException("Invalid local OBJ path.");
        var requested="assets/"+relative;
        var asset=project.Assets.FirstOrDefault(a=>string.Equals(a.RelativePath.Replace('\\','/'),requested,StringComparison.OrdinalIgnoreCase))
            ??throw new InvalidDataException("OBJ is not registered in the local project.");
        var path=GameProjectStore.GetSafeAssetFilePath(project,asset.RelativePath.Replace('\\',Path.DirectorySeparatorChar).Replace('/',Path.DirectorySeparatorChar));
        byte[] bytes;
        using(var stream=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read))
        {
            if(stream.Length<=0||stream.Length>MaxFileBytes)throw new InvalidDataException("Local OBJ size limit exceeded.");
            bytes=new byte[(int)stream.Length];stream.ReadExactly(bytes);
            if(stream.ReadByte()!=-1)throw new InvalidDataException("OBJ changed during loading.");
        }
        var vertices=new List<Vector3>();
        var triangles=new List<Triangle>();
        var indexedTriangles=new List<IndexedTriangle>();
        using var reader=new StringReader(new UTF8Encoding(false,true).GetString(bytes));
        while(reader.ReadLine() is {} line)
        {
            var comment=line.IndexOf('#');if(comment>=0)line=line[..comment];
            if(line.Length>16384)throw new InvalidDataException("Local OBJ line limit exceeded.");
            var fields=line.Split((char[]?)null,StringSplitOptions.RemoveEmptyEntries);
            if(fields.Length==0)continue;
            if(fields[0]=="v")
            {
                if(fields.Length!=4||vertices.Count>=MaxVertices)throw new InvalidDataException("Invalid OBJ vertex or vertex limit.");
                float Read(int i)=>float.TryParse(fields[i],NumberStyles.Float,CultureInfo.InvariantCulture,out var n)&&float.IsFinite(n)&&Math.Abs(n)<=1e6f
                    ?n:throw new InvalidDataException("Invalid OBJ coordinate.");
                vertices.Add(new(Read(1),Read(2),Read(3)));
            }
            else if(fields[0]=="f")
            {
                if(fields.Length<4||fields.Length>257||triangles.Count+fields.Length-3>MaxTriangles)
                    throw new InvalidDataException("OBJ face or triangle limit exceeded.");
                int Index(string field)
                {
                    if(!int.TryParse(field.Split('/')[0],NumberStyles.Integer,CultureInfo.InvariantCulture,out var n)||n==0)
                        throw new InvalidDataException("Invalid OBJ face index.");
                    var i=n<0?(long)vertices.Count+n:(long)n-1;
                    if(i<0||i>=vertices.Count)throw new InvalidDataException("OBJ face index outside vertices.");
                    return (int)i;
                }
                var v=fields.Skip(1).Select(Index).ToArray();
                for(var i=1;i<v.Length-1;i++)
                {
                    var a=vertices[v[0]];var b=vertices[v[i]];var c=vertices[v[i+1]];
                    if(Vector3.Cross(b-a,c-a).LengthSquared()<=1e-16f)throw new InvalidDataException("Degenerate OBJ triangle.");
                    triangles.Add(new(a,b,c));
                    indexedTriangles.Add(new(v[0],v[i],v[i+1]));
                }
            }
        }
        if(triangles.Count==0)throw new InvalidDataException("No OBJ triangles.");
        var min=triangles[0].A;var max=min;
        foreach(var triangle in triangles)
            foreach(var v in new[]{triangle.A,triangle.B,triangle.C}){min=Vector3.Min(min,v);max=Vector3.Max(max,v);}
        var size=max-min;
        if(size.X>1e6||size.Y>1e6||size.Z>1e6)throw new InvalidDataException("OBJ dimensions exceed local limits.");
        var center=min+size*.5f;
        Vector3 Normalize(Vector3 v)=>new(size.X>0?(v.X-center.X)/size.X:0,size.Y>0?(v.Y-center.Y)/size.Y:0,size.Z>0?(v.Z-center.Z)/size.Z:0);
        return new Mesh(asset.RelativePath.Replace('\\','/'),size,
            triangles.Select(t=>new Triangle(Normalize(t.A),Normalize(t.B),Normalize(t.C))).ToArray(),vertices.ToArray(),indexedTriangles.ToArray());
    }
}

using System.IO;
using System.Text.Json;

namespace BullerStudio.Services;

internal sealed record LocalDataStoreVersion(string Id,string? Json,string Metadata,long[] UserIds,long Created,long Updated)
{
    internal bool Deleted => Json is null;
}

internal sealed class LocalDataStoreFile
{
    internal const string FileName="bullerstudio-datastore-v1.json";
    private const int MaximumBytes=8*1024*1024;
    private const int MaximumKeys=512;
    private const int MaximumVersions=16;
    private Dictionary<string,List<LocalDataStoreVersion>> memory=new(StringComparer.Ordinal);

    internal static LocalDataStoreVersion? Latest(Dictionary<string,List<LocalDataStoreVersion>> state,string key) =>
        state.TryGetValue(key,out var versions)?versions.LastOrDefault():null;

    internal static LocalDataStoreVersion AddVersion(Dictionary<string,List<LocalDataStoreVersion>> state,string key,string? json,string metadata,long[] userIds)
    {
        if(!state.TryGetValue(key,out var versions))
        {
            if(state.Count>=MaximumKeys) throw new InvalidOperationException("Local data store key limit reached.");
            state[key]=versions=[];
        }
        var now=DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var last=versions.LastOrDefault();
        var created=last is null || last.Deleted?now:last.Created;
        var version=new LocalDataStoreVersion(Guid.NewGuid().ToString("N"),json,metadata,userIds,created,Math.Max(now,created));
        versions.Add(version);
        if(versions.Count>MaximumVersions) versions.RemoveRange(0,versions.Count-MaximumVersions);
        return version;
    }

    internal T Access<T>(string projectPath,Func<Dictionary<string,List<LocalDataStoreVersion>>,(T Result,bool Changed)> operation)
    {
        if(string.IsNullOrEmpty(projectPath))
        {
            var candidate=memory.ToDictionary(pair=>pair.Key,pair=>pair.Value.ToList(),StringComparer.Ordinal);
            var (result,changed)=operation(candidate);
            if(changed)
            {
                _=Serialize(candidate);
                memory=candidate;
            }
            return result;
        }
        var root=Path.GetFullPath(projectPath);
        if(!Directory.Exists(root)) throw new IOException("Local data store project folder does not exist.");
        var file=Path.Combine(root,FileName);
        var lockFile=Path.Combine(root,FileName+".lock");
        RejectRedirect(lockFile);
        RejectRedirect(file);
        using var guard=new FileStream(lockFile,FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);
        RejectRedirect(file);
        var state=Load(file);
        var (value,modified)=operation(state);
        if(modified) Save(file,state);
        return value;
    }

    private static void RejectRedirect(string path)
    {
        try
        {
            if(new FileInfo(path).LinkTarget is not null) throw new IOException("Local data store path is a symbolic link.");
            var flags=File.GetAttributes(path);
            if((flags&(FileAttributes.ReparsePoint|FileAttributes.Directory))!=0)
                throw new IOException("Local data store path is not a regular file.");
        }
        catch(FileNotFoundException) { }
    }

    private static Dictionary<string,List<LocalDataStoreVersion>> Load(string path)
    {
        if(!File.Exists(path)) return new(StringComparer.Ordinal);
        using var stream=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read);
        if(stream.Length>MaximumBytes) throw new IOException("Local data store exceeds its size limit.");
        var state=JsonSerializer.Deserialize<Dictionary<string,List<LocalDataStoreVersion>>>(stream)
            ?? throw new IOException("Local data store file is invalid.");
        if(state.Count>MaximumKeys || state.Any(pair=>pair.Value is null || pair.Value.Count is <1 or >MaximumVersions
            || pair.Value.Any(version=>version is null || string.IsNullOrEmpty(version.Id) || version.Metadata is null || version.UserIds is null)))
            throw new IOException("Local data store file is invalid.");
        foreach(var versions in state.Values)
            foreach(var version in versions)
            {
                if(version.Created<0 || version.Updated<version.Created || version.UserIds.Length>64
                    || version.UserIds.Any(id=>id==0 || id < -9007199254740991L || id>9007199254740991L))
                    throw new IOException("Local data store version is invalid.");
                using var metadata=JsonDocument.Parse(version.Metadata);
                if(metadata.RootElement.ValueKind!=JsonValueKind.Object)
                    throw new IOException("Local data store metadata is invalid.");
                if(version.Json is { } json)
                {
                    using var document=JsonDocument.Parse(json);
                    if(document.RootElement.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
                        throw new IOException("Local data store value is invalid.");
                }
            }
        return state;
    }

    private static byte[] Serialize(Dictionary<string,List<LocalDataStoreVersion>> state)
    {
        var bytes=JsonSerializer.SerializeToUtf8Bytes(state);
        if(bytes.Length>MaximumBytes) throw new IOException("Local data store exceeds its size limit.");
        return bytes;
    }

    private static void Save(string path,Dictionary<string,List<LocalDataStoreVersion>> state)
    {
        var bytes=Serialize(state);
        var temporary=path+"."+Guid.NewGuid().ToString("N")+".tmp";
        var created=false;
        try
        {
            using(var stream=new FileStream(temporary,FileMode.CreateNew,FileAccess.Write,FileShare.None))
            {
                created=true;
                stream.Write(bytes);
                stream.Flush(true);
            }
            RejectRedirect(path);
            File.Move(temporary,path,true);
        }
        finally
        {
            if(created && File.Exists(temporary)) File.Delete(temporary);
        }
    }
}

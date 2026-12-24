using System.IO;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private readonly LocalDataStoreFile localDataFile=new();
    private const string LocalGlobalStoreScope="u";

    private static bool IsLocalGlobalStorePath(string[]? path)=>path is {Length:3}
        && path[0]==string.Empty && path[1]==LocalGlobalStoreScope && !string.IsNullOrEmpty(path[2]);

    private Table CreateLocalDataStoreService()
    {
        var service=LocalMemoryQueueObject("DataStoreService","DataStoreService");
        var handles=new Dictionary<(string,string,bool),Table>();
        Table GetHandle(string name,string scope,bool allScopes)
        {
            if(!handles.TryGetValue((name,scope,allScopes),out var store))
            {
                if(handles.Count>=256) throw new ScriptRuntimeException("Local data store handle limit reached.");
                handles[(name,scope,allScopes)]=store=CreateLocalDataStore(name,scope,allScopes);
            }
            return store;
        }
        service.Set("GetGlobalDataStore",DynValue.NewCallback((_,args)=>
        {
            RequireLocalDataStoreServer();
            if(args.Count!=GetServiceMethodArgumentIndex(service,args))
                throw new ScriptRuntimeException("GetGlobalDataStore expects no arguments.");
            return DynValue.NewTable(GetHandle(string.Empty,LocalGlobalStoreScope,false));
        }));
        service.Set("GetDataStore",DynValue.NewCallback((_,args)=>
        {
            RequireLocalDataStoreServer();
            var i=GetServiceMethodArgumentIndex(service,args);
            if(args.Count<i+1 || args.Count>i+3) throw new ScriptRuntimeException("GetDataStore expects a name, optional scope, and DataStoreOptions.");
            var name=LocalDataStoreName(args[i]);
            var scope=args.Count>i+1&&!args[i+1].IsNil()?LocalDataStoreName(args[i+1]):"global";
            var allScopes=false;
            if(args.Count>i+2&&!args[i+2].IsNil())
            {
                if(ReadLiveInstance(args[i+2]) is not { Type:"DataStoreOptions" } options)
                    throw new ScriptRuntimeException("Expected live DataStoreOptions.");
                allScopes=options.DataStoreAllScopes;
            }
            return DynValue.NewTable(GetHandle(name,scope,allScopes));
        }));
        InstallLocalOrderedDataStores(service);
        InstallLocalDataStoreListing(service);
        InstallLocalStoreBudgetMethods(service);
        service.ReadOnly=true;
        return service;
    }

    private void RequireLocalDataStoreServer()
    {
        if(currentGameScript is not { } owner || !IsTaskOwnerActive(owner) || IsClientScriptContext(FindScriptNode(owner.Id)))
            throw new ScriptRuntimeException("Local data stores require a server script.");
    }

    private static string LocalDataStoreName(DynValue value)
    {
        if(value.Type!=DataType.String || string.IsNullOrEmpty(value.String) || Encoding.UTF8.GetByteCount(value.String)>128)
            throw new ScriptRuntimeException("Local data store names, scopes and keys must be nonempty strings of at most 128 UTF-8 bytes.");
        return value.String;
    }

    private T LocalDataAccess<T>(Func<Dictionary<string,List<LocalDataStoreVersion>>,(T Result,bool Changed)> operation)
    {
        try { return localDataFile.Access(project.ProjectPath,operation); }
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or JsonException or InvalidOperationException)
        { throw new ScriptRuntimeException("Local data store error: "+ex.Message); }
    }

    private DynValue DecodeLocalStoreValue(LocalDataStoreVersion? version)
    {
        if(version?.Json is not { } json) return DynValue.Nil;
        using var document=JsonDocument.Parse(json);
        return JsonElementToDynValue(document.RootElement);
    }

    private DynValue DecodeLocalStoreMetadata(string metadata)
    {
        using var document=JsonDocument.Parse(metadata);
        return JsonElementToDynValue(document.RootElement);
    }

    private DynValue LocalStoreKeyInfo(LocalDataStoreVersion? version)
    {
        if(version is null || version.Deleted) return DynValue.Nil;
        var info=new Table(script);
        runtimeTypeTags.Add(info,new LuaXTypeTag("DataStoreKeyInfo"));
        info.Set("Version",DynValue.NewString(version.Id));
        info.Set("CreatedTime",DynValue.NewNumber(version.Created));
        info.Set("UpdatedTime",DynValue.NewNumber(version.Updated));
        info.Set("GetMetadata",DynValue.NewCallback((_,_)=>DecodeLocalStoreMetadata(version.Metadata)));
        info.Set("GetUserIds",DynValue.NewCallback((_,_)=>
        {
            var table=new Table(script);
            for(var i=0;i<version.UserIds.Length;i++) table.Set(i+1,DynValue.NewNumber(version.UserIds[i]));
            return DynValue.NewTable(table);
        }));
        info.ReadOnly=true;
        return DynValue.NewTable(info);
    }

    private DynValue LocalStoreTuple(LocalDataStoreVersion? version)=>
        DynValue.NewTuple(DecodeLocalStoreValue(version),LocalStoreKeyInfo(version));

    private long[] ReadLocalStoreUserIds(DynValue value)
    {
        if(value.IsNil()) return [];
        if(value.Type!=DataType.Table || runtimeTypeTags.TryGetValue(value.Table,out _))
            throw new ScriptRuntimeException("Data store user IDs must be an array.");
        var pairs=value.Table.Pairs.Take(65).ToArray();
        if(pairs.Length>64 || pairs.Any(pair=>pair.Key.Type!=DataType.Number || pair.Key.Number<1 || pair.Key.Number>pairs.Length
            || Math.Truncate(pair.Key.Number)!=pair.Key.Number || pair.Value.Type!=DataType.Number
            || !double.IsFinite(pair.Value.Number) || pair.Value.Number==0 || Math.Abs(pair.Value.Number)>9007199254740991d
            || Math.Truncate(pair.Value.Number)!=pair.Value.Number))
            throw new ScriptRuntimeException("Data store user IDs must be a bounded dense array of nonzero exact integers (negative IDs are local offline identities).");
        return pairs.OrderBy(pair=>pair.Key.Number).Select(pair=>(long)pair.Value.Number).Distinct().ToArray();
    }

    private string ReadLocalStoreMetadata(DynValue value)
    {
        if(value.IsNil()) return "{}";
        if(value.Type!=DataType.Table || runtimeTypeTags.TryGetValue(value.Table,out _) || value.Table.Pairs.Any(pair=>pair.Key.Type!=DataType.String))
            throw new ScriptRuntimeException("Data store metadata must be a dictionary.");
        if(!value.Table.Pairs.Any()) return "{}";
        return EncodeLocalMemoryValue(value);
    }

    private string ReadLocalStoreWriteOptions(DynValue option,string className)
    {
        if(option.IsNil()) return "{}";
        if(ReadLiveInstance(option) is not { } data || data.Type!=className)
            throw new ScriptRuntimeException("Expected live "+className+".");
        return data.DataStoreMetadataJson??"{}";
    }

    private Table CreateLocalDataStore(string name,string scope,bool allScopes)
    {
        var store=LocalMemoryQueueObject("DataStore",name.Length==0?"GlobalDataStore":name);
        store.Set("IsA",DynValue.NewCallback((_,args)=>
        {
            var i=GetServiceMethodArgumentIndex(store,args);
            return DynValue.NewBoolean(args.Count==i+1 && args[i].Type==DataType.String && args[i].String is "Instance" or "GlobalDataStore" or "DataStore");
        }));
        string Key(DynValue arg)
        {
            var key=LocalDataStoreName(arg);
            if(!allScopes) return JsonSerializer.Serialize(new[]{name,scope,key});
            var index=key.IndexOf('/');
            if(index<=0 || index==key.Length-1) throw new ScriptRuntimeException("AllScopes keys must have the form scope/key.");
            return JsonSerializer.Serialize(new[]{name,key[..index],key[(index+1)..]});
        }
        int Args(CallbackArguments args,int min,int max)
        {
            RequireLocalDataStoreServer();
            var i=GetServiceMethodArgumentIndex(store,args);
            if(args.Count<i+min || args.Count>i+max) throw new ScriptRuntimeException("Invalid local data store arguments.");
            return i;
        }
        store.Set("BatchGetAsync",DynValue.NewCallback((_,_)=>
        {
            RequireLocalDataStoreServer();
            throw new ScriptRuntimeException("BatchGetAsync is currently supported only on OrderedDataStore.");
        }));
        store.Set("GetAsync",DynValue.NewCallback((_,args)=>
        {
            var i=Args(args,1,2);
            if(args.Count>i+1&&!args[i+1].IsNil() && ReadLiveInstance(args[i+1]) is not {Type:"DataStoreGetOptions"})
                throw new ScriptRuntimeException("Expected live DataStoreGetOptions.");
            var key=Key(args[i]);
            ConsumeLocalStoreBudget("StandardRead");
            return LocalStoreTuple(LocalDataAccess(state=>(LocalDataStoreFile.Latest(state,key),false)));
        }));
        InstallLocalDataStoreVersions(store,Key);
        store.Set("GetVersionAsync",DynValue.NewCallback((_,args)=>
        {
            var i=Args(args,2,2);
            var key=Key(args[i]);
            var id=LocalDataStoreName(args[i+1]);
            ConsumeLocalStoreBudget("StandardRead");
            return LocalStoreTuple(LocalDataAccess(state=>(state.TryGetValue(key,out var versions)?versions.FirstOrDefault(version=>version.Id==id):null,false)));
        }));
        store.Set("GetVersionAtTimeAsync",DynValue.NewCallback((_,args)=>
        {
            var i=Args(args,2,2);
            var key=Key(args[i]);
            var timestamp=args[i+1];
            var now=DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            if(timestamp.Type!=DataType.Number || !double.IsFinite(timestamp.Number) || timestamp.Number<=0
                || timestamp.Number!=Math.Truncate(timestamp.Number) || timestamp.Number>now+600000L)
                throw new ScriptRuntimeException("GetVersionAtTimeAsync requires positive integer Unix milliseconds, at most ten minutes in the future.");
            ConsumeLocalStoreBudget("StandardRead");
            return LocalStoreTuple(LocalDataAccess(state=>
            {
                LocalDataStoreVersion? selected=null;
                if(state.TryGetValue(key,out var versions))
                    foreach(var version in versions)
                        if(version.Updated<=timestamp.Number && (selected is null || version.Updated>=selected.Updated))
                            selected=version;
                return(selected,false);
            }));
        }));
        store.Set("SetAsync",DynValue.NewCallback((_,args)=>
        {
            var i=Args(args,2,4);
            var key=Key(args[i]);
            var json=EncodeLocalMemoryValue(args[i+1]);
            var ids=ReadLocalStoreUserIds(args.Count>i+2?args[i+2]:DynValue.Nil);
            var metadata=ReadLocalStoreWriteOptions(args.Count>i+3?args[i+3]:DynValue.Nil,"DataStoreSetOptions");
            ConsumeLocalStoreBudget("StandardWrite");
            var version=LocalDataAccess(state=>(LocalDataStoreFile.AddVersion(state,key,json,metadata,ids),true));
            return DynValue.NewString(version.Id);
        }));
        store.Set("RemoveAsync",DynValue.NewCallback((_,args)=>
        {
            var i=Args(args,1,1);
            var key=Key(args[i]);
            ConsumeLocalStoreBudget("StandardRemove");
            var prior=LocalDataAccess(state=>
            {
                var old=LocalDataStoreFile.Latest(state,key);
                if(old is null || old.Deleted) return(old,false);
                LocalDataStoreFile.AddVersion(state,key,null,"{}",[]);
                return(old,true);
            });
            return LocalStoreTuple(prior);
        }));
        store.Set("IncrementAsync",DynValue.NewCallback((_,args)=>
        {
            var i=Args(args,1,4);
            var key=Key(args[i]);
            var delta=args.Count>i+1&&!args[i+1].IsNil()?ExactStoreInteger(args[i+1]):1;
            var ids=ReadLocalStoreUserIds(args.Count>i+2?args[i+2]:DynValue.Nil);
            var metadata=ReadLocalStoreWriteOptions(args.Count>i+3?args[i+3]:DynValue.Nil,"DataStoreIncrementOptions");
            ConsumeLocalStoreBudget("StandardWrite");
            var version=LocalDataAccess(state=>
            {
                var old=DecodeLocalStoreValue(LocalDataStoreFile.Latest(state,key));
                var number=(old.IsNil()?0:ExactStoreInteger(old))+delta;
                if(Math.Abs(number)>9007199254740991d) throw new ScriptRuntimeException("Data store integer would lose precision.");
                return(LocalDataStoreFile.AddVersion(state,key,JsonSerializer.Serialize(number),metadata,ids),true);
            });
            return LocalStoreTuple(version);
        }));
        store.Set("UpdateAsync",DynValue.NewCallback((context,args)=>
        {
            var i=Args(args,2,2);
            var key=Key(args[i]);
            if(args[i+1].Type!=DataType.Function) throw new ScriptRuntimeException("UpdateAsync expects a transform callback.");
            for(var attempt=0;attempt<8;attempt++)
            {
                ConsumeLocalStoreBudget("StandardRead");
                var old=LocalDataAccess(state=>(LocalDataStoreFile.Latest(state,key),false));
                var result=context.Call(args[i+1],DecodeLocalStoreValue(old),LocalStoreKeyInfo(old));
                var values=result.Type==DataType.Tuple?result.Tuple:[result];
                if(values.Length==0 || values[0].IsNil()) return LocalStoreTuple(null);
                var json=EncodeLocalMemoryValue(values[0]);
                var ids=ReadLocalStoreUserIds(values.Length>1?values[1]:DynValue.Nil);
                var metadata=ReadLocalStoreMetadata(values.Length>2?values[2]:DynValue.Nil);
                ConsumeLocalStoreBudget("StandardWrite");
                var inserted=LocalDataAccess(state=>
                {
                    if(LocalDataStoreFile.Latest(state,key)?.Id!=old?.Id) return((LocalDataStoreVersion?)null,false);
                    return(LocalDataStoreFile.AddVersion(state,key,json,metadata,ids),true);
                });
                if(inserted is not null) return LocalStoreTuple(inserted);
            }
            throw new ScriptRuntimeException("Local data store update retry limit reached.");
        }));
        InstallLocalDataStoreKeys(store,name,scope,allScopes);
        store.ReadOnly=true;
        return store;
    }

    private static double ExactStoreInteger(DynValue value)
    {
        if(value.Type!=DataType.Number || !double.IsFinite(value.Number) || Math.Abs(value.Number)>9007199254740991d || Math.Truncate(value.Number)!=value.Number)
            throw new ScriptRuntimeException("Local data store increment requires exact integers.");
        return value.Number;
    }
}

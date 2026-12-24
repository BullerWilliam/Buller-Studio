using System.Text;
using System.Text.Json;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private sealed record LocalKeyFilter(string Store,string Scope,bool AllScopes,string Prefix,bool ExcludeDeleted);
    private sealed record LocalKeyEntry(string Name,string Path);

    private void InstallLocalDataStoreKeys(Table store,string name,string scope,bool allScopes)
    {
        store.Set("ListKeysAsync",DynValue.NewCallback((_,args) =>
        {
            RequireLocalDataStoreServer();
            var i = GetServiceMethodArgumentIndex(store,args);
            if (args.Count > i+4) throw new ScriptRuntimeException("ListKeysAsync expects optional prefix, page size, cursor and excludeDeleted.");
            string TextArgument(int offset,int maximum)
            {
                if(args.Count<=i+offset || args[i+offset].IsNil()) return "";
                var value=args[i+offset];
                if(value.Type!=DataType.String || Encoding.UTF8.GetByteCount(value.String)>maximum)
                    throw new ScriptRuntimeException("Invalid local data store key listing text argument.");
                return value.String;
            }
            var prefix=TextArgument(0,allScopes?257:128);
            var size=args.Count>i+1&&!args[i+1].IsNil()?ExactStoreInteger(args[i+1]):0;
            if(size<0 || size>100) throw new ScriptRuntimeException("Local key listing page size must be 0 to 100.");
            if(size==0) size=50;
            var cursor=TextArgument(2,16384);
            var exclude=false;
            if(args.Count>i+3&&!args[i+3].IsNil())
            {
                if(args[i+3].Type!=DataType.Boolean) throw new ScriptRuntimeException("excludeDeleted must be a boolean.");
                exclude=args[i+3].Boolean;
            }
            var filter=new LocalKeyFilter(name,scope,allScopes,prefix,exclude);
            return DynValue.NewTable(CreateLocalKeyPages(filter,(int)size,DecodeLocalKeyCursor(filter,cursor)));
        }));
    }

    private static LocalKeyEntry? ReadLocalKeyEntry(LocalKeyFilter filter,string path)
    {
        var components=JsonSerializer.Deserialize<string[]>(path);
        if(components is {Length:4} && components[0]=="ordered") return null;
        if(!IsLocalGlobalStorePath(components) && (components is not {Length:3} || components.Any(string.IsNullOrEmpty)))
            throw new ScriptRuntimeException("Invalid local data store key structure.");
        if(components![0]!=filter.Store || (!filter.AllScopes && components[1]!=filter.Scope)) return null;
        var name=filter.AllScopes?components[1]+"/"+components[2]:components[2];
        return name.StartsWith(filter.Prefix,StringComparison.Ordinal)?new LocalKeyEntry(name,path):null;
    }

    private static string EncodeLocalKeyCursor(LocalKeyFilter filter,LocalKeyEntry entry) =>
        "localkeys1:"+Convert.ToBase64String(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new[]{
            filter.Store,filter.Scope,filter.AllScopes?"1":"0",filter.Prefix,filter.ExcludeDeleted?"1":"0",entry.Path})));

    private static LocalKeyEntry? DecodeLocalKeyCursor(LocalKeyFilter filter,string cursor)
    {
        if(cursor.Length==0) return null;
        try
        {
            if(!cursor.StartsWith("localkeys1:",StringComparison.Ordinal)) throw new FormatException();
            var parts=JsonSerializer.Deserialize<string[]>(Convert.FromBase64String(cursor[11..]));
            if(parts is not {Length:6} || parts[0]!=filter.Store || parts[1]!=filter.Scope || parts[2]!=(filter.AllScopes?"1":"0")
                || parts[3]!=filter.Prefix || parts[4]!=(filter.ExcludeDeleted?"1":"0") || string.IsNullOrEmpty(parts[5])) throw new FormatException();
            var entry=ReadLocalKeyEntry(filter,parts[5]);
            if(entry is null || EncodeLocalKeyCursor(filter,entry)!=cursor) throw new FormatException();
            return entry;
        }
        catch(Exception ex) when(ex is FormatException or JsonException or ScriptRuntimeException)
        { throw new ScriptRuntimeException("Invalid local key listing cursor."); }
    }

    private static int CompareLocalKeyEntries(LocalKeyEntry first,LocalKeyEntry second)
    {
        var compare=StringComparer.Ordinal.Compare(first.Name,second.Name);
        return compare!=0?compare:StringComparer.Ordinal.Compare(first.Path,second.Path);
    }

    private LocalKeyEntry[] ReadLocalKeys(LocalKeyFilter filter,LocalKeyEntry? after,int size)
    {
        ConsumeLocalStoreBudget("StandardList");
        return LocalDataAccess(state =>
        {
            var entries=new List<LocalKeyEntry>();
            foreach(var (path,versions) in state)
            {
                var entry=ReadLocalKeyEntry(filter,path);
                if(entry is null || (after is not null && CompareLocalKeyEntries(entry,after)<=0)
                    || (filter.ExcludeDeleted && versions[^1].Deleted)) continue;
                entries.Add(entry);
            }
            entries.Sort(CompareLocalKeyEntries);
            return(entries.Take(size+1).ToArray(),false);
        });
    }

    private Table CreateLocalKeyPages(LocalKeyFilter filter,int size,LocalKeyEntry? after)
    {
        var table=LocalMemoryQueueObject("DataStoreKeyPages","DataStoreKeyPages");
        var entries=ReadLocalKeys(filter,after,size);
        bool Finished()=>entries.Length<=size;
        void UpdatePageProperties()
        {
            table.ReadOnly=false;
            table.Set("IsFinished",DynValue.NewBoolean(Finished()));
            table.Set("Cursor",DynValue.NewString(Finished()?"":EncodeLocalKeyCursor(filter,entries[size-1])));
            table.ReadOnly=true;
        }
        table.Set("IsA",DynValue.NewCallback((_,args) =>
        {
            var i=GetServiceMethodArgumentIndex(table,args);
            return DynValue.NewBoolean(args.Count==i+1 && args[i].Type==DataType.String
                && args[i].String is "Object" or "Instance" or "Pages" or "DataStoreKeyPages");
        }));
        table.Set("GetCurrentPage",DynValue.NewCallback((_,args) =>
        {
            RequireLocalDataStoreServer();
            if(args.Count!=GetServiceMethodArgumentIndex(table,args)) throw new ScriptRuntimeException("GetCurrentPage expects no arguments.");
            var page=new Table(script);
            for(var j=0;j<Math.Min(size,entries.Length);j++)
            {
                var entry=entries[j];
                var item=LocalMemoryQueueObject("DataStoreKey",entry.Name);
                item.Set("KeyName",DynValue.NewString(entry.Name));
                item.Set("IsA",DynValue.NewCallback((_,typeArgs) =>
                {
                    var i=GetServiceMethodArgumentIndex(item,typeArgs);
                    return DynValue.NewBoolean(typeArgs.Count==i+1 && typeArgs[i].Type==DataType.String
                        && typeArgs[i].String is "Object" or "Instance" or "DataStoreKey");
                }));
                item.ReadOnly=true;
                page.Set(j+1,DynValue.NewTable(item));
            }
            return DynValue.NewTable(page);
        }));
        table.Set("AdvanceToNextPageAsync",DynValue.NewCallback((_,args) =>
        {
            RequireLocalDataStoreServer();
            if(args.Count!=GetServiceMethodArgumentIndex(table,args) || Finished()) throw new ScriptRuntimeException("No next local key listing page.");
            entries=ReadLocalKeys(filter,entries[size-1],size);
            UpdatePageProperties();
            return DynValue.Nil;
        }));
        UpdatePageProperties();
        return table;
    }
}

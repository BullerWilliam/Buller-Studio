using System.Text;
using System.Text.Json;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private readonly record struct LocalSortKey(int Kind,double Number,string? Text) : IComparable<LocalSortKey>
    {
        public int CompareTo(LocalSortKey other)
        {
            var rank=Kind.CompareTo(other.Kind);
            if(rank!=0) return rank;
            return Kind switch
            {
                0=>Number.CompareTo(other.Number),
                1=>StringComparer.Ordinal.Compare(Text,other.Text),
                _=>0
            };
        }
        public DynValue ToLua()=>Kind switch
        {
            0=>DynValue.NewNumber(Number),
            1=>DynValue.NewString(Text!),
            _=>DynValue.Nil
        };
    }

    private sealed record LocalSortedMapItem(string Json,LocalSortKey SortKey,double Expires);
    private sealed record LocalSortedMapBound(string? Key,LocalSortKey SortKey);
    private readonly Dictionary<string,Dictionary<string,LocalSortedMapItem>> localMemorySortedMaps=new(StringComparer.Ordinal);

    private void InstallLocalSortDirectionEnum(Table enums)
    {
        var sort=new Table(script);
        sort.Set("Ascending",DynValue.NewString("Ascending"));
        sort.Set("Descending",DynValue.NewString("Descending"));
        sort.ReadOnly=true;
        enums.Set("SortDirection",DynValue.NewTable(sort));
    }

    private void InstallLocalMemorySortedMaps(Table service)
    {
        service.Set("GetSortedMap",DynValue.NewCallback((_,args)=>
        {
            var i=GetServiceMethodArgumentIndex(service,args);
            if(args.Count!=i+1) throw new ScriptRuntimeException("GetSortedMap expects a name.");
            var name=SortedMapKey(args[i]);
            if(!localMemorySortedMaps.ContainsKey(name))
            {
                if(localMemorySortedMaps.Count>=128) throw new ScriptRuntimeException("Local sorted map name limit reached.");
                localMemorySortedMaps.Add(name,new(StringComparer.Ordinal));
            }
            return DynValue.NewTable(CreateLocalMemorySortedMap(name));
        }));
    }

    private static string SortedMapKey(DynValue value)
    {
        if(value.Type!=DataType.String || string.IsNullOrEmpty(value.String) || Encoding.UTF8.GetByteCount(value.String)>128)
            throw new ScriptRuntimeException("Sorted map names and keys must be nonempty strings of at most 128 UTF-8 bytes.");
        return value.String;
    }

    private static LocalSortKey ReadSortedMapSortKey(DynValue value)
    {
        if(value.IsNil()) return new(2,0,null);
        if(value.Type==DataType.Number && double.IsFinite(value.Number)) return new(0,value.Number,null);
        if(value.Type==DataType.String && Encoding.UTF8.GetByteCount(value.String)<=128) return new(1,0,value.String);
        throw new ScriptRuntimeException("Sorted map sort keys must be finite numbers or strings of at most 128 UTF-8 bytes.");
    }

    private LocalSortedMapBound? ReadSortedMapBound(DynValue value)
    {
        if(value.IsNil()) return null;
        if(value.Type!=DataType.Table || runtimeTypeTags.TryGetValue(value.Table,out _))
            throw new ScriptRuntimeException("Sorted map bounds must be dictionaries containing key and/or sortKey.");
        string? key=null;
        var sort=new LocalSortKey(2,0,null);
        foreach(var pair in value.Table.Pairs)
        {
            if(pair.Key.Type!=DataType.String) throw new ScriptRuntimeException("Invalid sorted map bound.");
            if(pair.Key.String=="key") key=SortedMapKey(pair.Value);
            else if(pair.Key.String=="sortKey") sort=ReadSortedMapSortKey(pair.Value);
            else throw new ScriptRuntimeException("Invalid sorted map bound member.");
        }
        if(key is null && sort.Kind==2) throw new ScriptRuntimeException("Sorted map bound must contain key and/or sortKey.");
        return new LocalSortedMapBound(key,sort);
    }

    private static int CompareSortedMapBound(KeyValuePair<string,LocalSortedMapItem> entry,LocalSortedMapBound bound)
    {
        var sort=entry.Value.SortKey.CompareTo(bound.SortKey);
        return sort!=0 || bound.Key is null?sort:StringComparer.Ordinal.Compare(entry.Key,bound.Key);
    }

    private Dictionary<string,LocalSortedMapItem> SortedMapEntries(string name)
    {
        if(!localMemorySortedMaps.TryGetValue(name,out var map)) throw new ScriptRuntimeException("Local sorted map no longer exists.");
        foreach(var key in map.Where(pair=>pair.Value.Expires<=simulationTime).Select(pair=>pair.Key).ToArray())
            map.Remove(key);
        return map;
    }

    private DynValue DecodeSortedMapValue(LocalSortedMapItem? item)
    {
        if(item is null) return DynValue.Nil;
        using var document=JsonDocument.Parse(item.Json);
        return JsonElementToDynValue(document.RootElement);
    }

    private DynValue SortedMapTuple(LocalSortedMapItem? item) =>
        DynValue.NewTuple(DecodeSortedMapValue(item),item?.SortKey.ToLua()??DynValue.Nil);

    private bool SetSortedMapValue(string name,string key,DynValue value,double expiration,LocalSortKey sort)
    {
        var json=EncodeLocalMemoryValue(value);
        foreach(var mapName in localMemorySortedMaps.Keys) SortedMapEntries(mapName);
        var map=SortedMapEntries(name);
        var existed=map.ContainsKey(key);
        if(!existed && localMemorySortedMaps.Values.Sum(items=>items.Count)>=512)
            throw new ScriptRuntimeException("Local sorted map item limit reached.");
        map[key]=new LocalSortedMapItem(json,sort,simulationTime+expiration);
        return existed;
    }

    private Table CreateLocalMemorySortedMap(string name)
    {
        var table=LocalMemoryQueueObject("MemoryStoreSortedMap",name);
        int Args(CallbackArguments args,int min,int max)
        {
            var i=GetServiceMethodArgumentIndex(table,args);
            if(args.Count<i+min || args.Count>i+max) throw new ScriptRuntimeException("Invalid local sorted map arguments.");
            return i;
        }
        table.Set("GetAsync",DynValue.NewCallback((_,args)=>
        {
            var i=Args(args,1,1);
            return SortedMapTuple(SortedMapEntries(name).GetValueOrDefault(SortedMapKey(args[i])));
        }));
        table.Set("SetAsync",DynValue.NewCallback((_,args)=>
        {
            var i=Args(args,3,4);
            var key=SortedMapKey(args[i]);
            var expiration=QueueNumber(args[i+2],"expiration",double.Epsilon,3888000);
            var sort=ReadSortedMapSortKey(args.Count>i+3?args[i+3]:DynValue.Nil);
            return DynValue.NewBoolean(SetSortedMapValue(name,key,args[i+1],expiration,sort));
        }));
        table.Set("RemoveAsync",DynValue.NewCallback((_,args)=>
        {
            var i=Args(args,1,1);
            SortedMapEntries(name).Remove(SortedMapKey(args[i]));
            return DynValue.Nil;
        }));
        table.Set("GetSizeAsync",DynValue.NewCallback((_,args)=>
        {
            Args(args,0,0);
            return DynValue.NewNumber(SortedMapEntries(name).Count);
        }));
        table.Set("UpdateAsync",DynValue.NewCallback((context,args)=>
        {
            var i=Args(args,3,3);
            var key=SortedMapKey(args[i]);
            if(args[i+1].Type is not (DataType.Function or DataType.ClrFunction))
                throw new ScriptRuntimeException("UpdateAsync expects a transform callback.");
            var expiration=QueueNumber(args[i+2],"expiration",double.Epsilon,3888000);
            for(var attempt=0;attempt<8;attempt++)
            {
                var old=SortedMapEntries(name).GetValueOrDefault(key);
                var result=context.Call(args[i+1],DecodeSortedMapValue(old),old?.SortKey.ToLua()??DynValue.Nil);
                var values=result.Type==DataType.Tuple?result.Tuple:[result];
                if(values.Length==0 || values[0].IsNil()) return SortedMapTuple(null);
                var sort=ReadSortedMapSortKey(values.Length>1?values[1]:DynValue.Nil);
                if(!ReferenceEquals(old,SortedMapEntries(name).GetValueOrDefault(key))) continue;
                SetSortedMapValue(name,key,values[0],expiration,sort);
                return SortedMapTuple(SortedMapEntries(name)[key]);
            }
            throw new ScriptRuntimeException("Local sorted map update retry limit reached.");
        }));
        table.Set("GetRangeAsync",DynValue.NewCallback((_,args)=>
        {
            var i=Args(args,2,4);
            if(args[i].Type!=DataType.String || args[i].String is not ("Ascending" or "Descending"))
                throw new ScriptRuntimeException("GetRangeAsync expects Enum.SortDirection.");
            var count=QueueNumber(args[i+1],"count",1,200);
            if(count!=Math.Truncate(count)) throw new ScriptRuntimeException("GetRangeAsync count must be an integer.");
            var lower=ReadSortedMapBound(args.Count>i+2?args[i+2]:DynValue.Nil);
            var upper=ReadSortedMapBound(args.Count>i+3?args[i+3]:DynValue.Nil);
            var entries=SortedMapEntries(name).Where(entry=>(lower is null || CompareSortedMapBound(entry,lower)>0)
                &&(upper is null || CompareSortedMapBound(entry,upper)<0));
            var ordered=args[i].String=="Ascending"
                ?entries.OrderBy(entry=>entry.Value.SortKey).ThenBy(entry=>entry.Key,StringComparer.Ordinal)
                :entries.OrderByDescending(entry=>entry.Value.SortKey).ThenByDescending(entry=>entry.Key,StringComparer.Ordinal);
            var result=new Table(script);
            var index=1;
            foreach(var entry in ordered.Take((int)count))
            {
                var item=new Table(script);
                item.Set("key",DynValue.NewString(entry.Key));
                item.Set("value",DecodeSortedMapValue(entry.Value));
                item.Set("sortKey",entry.Value.SortKey.ToLua());
                result.Set(index++,DynValue.NewTable(item));
            }
            return DynValue.NewTable(result);
        }));
        table.ReadOnly=true;
        return table;
    }
}

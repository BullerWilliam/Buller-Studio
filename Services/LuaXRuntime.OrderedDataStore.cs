using System.Text.Json;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private void InstallLocalOrderedDataStores(Table service)
    {
        var handles=new Dictionary<(string,string),Table>();
        service.Set("GetOrderedDataStore",DynValue.NewCallback((_,args)=>
        {
            RequireLocalDataStoreServer();
            var i=GetServiceMethodArgumentIndex(service,args);
            if(args.Count<i+1 || args.Count>i+2)
                throw new ScriptRuntimeException("GetOrderedDataStore expects a name and optional scope.");
            var name=LocalDataStoreName(args[i]);
            var scope=args.Count>i+1&&!args[i+1].IsNil()?LocalDataStoreName(args[i+1]):"global";
            if(!handles.TryGetValue((name,scope),out var store))
            {
                if(handles.Count>=256) throw new ScriptRuntimeException("Local ordered store handle limit reached.");
                handles[(name,scope)]=store=CreateLocalOrderedDataStore(name,scope);
            }
            return DynValue.NewTable(store);
        }));
    }

    private static LocalDataStoreVersion SaveLocalOrderedValue(Dictionary<string,List<LocalDataStoreVersion>> state,string key,double number)
    {
        var version=LocalDataStoreFile.AddVersion(state,key,JsonSerializer.Serialize(number),"{}",[]);
        state[key]=[version];
        return version;
    }

    private DynValue OrderedStoreValue(LocalDataStoreVersion? version)
    {
        var value=DecodeLocalStoreValue(version);
        return value.IsNil()?DynValue.Nil:DynValue.NewNumber(ExactStoreInteger(value));
    }

    private DynValue OrderedStoreTuple(LocalDataStoreVersion? version)=>DynValue.NewTuple(OrderedStoreValue(version),DynValue.Nil);

    private Table CreateLocalOrderedDataStore(string name,string scope)
    {
        var table=LocalMemoryQueueObject("OrderedDataStore",name);
        table.Set("IsA",DynValue.NewCallback((_,args)=>
        {
            var i=GetServiceMethodArgumentIndex(table,args);
            return DynValue.NewBoolean(args.Count==i+1 && args[i].Type==DataType.String
                && args[i].String is "Object" or "Instance" or "GlobalDataStore" or "OrderedDataStore");
        }));
        int Args(CallbackArguments args,int min,int max)
        {
            RequireLocalDataStoreServer();
            var i=GetServiceMethodArgumentIndex(table,args);
            if(args.Count<i+min || args.Count>i+max) throw new ScriptRuntimeException("Invalid local ordered store arguments.");
            return i;
        }
        string Key(DynValue arg)=>JsonSerializer.Serialize(new[]{"ordered",name,scope,LocalDataStoreName(arg)});
        table.Set("BatchGetAsync",DynValue.NewCallback((_,args)=>
        {
            var i=Args(args,1,2);
            return ReadLocalOrderedBatch(args[i],args.Count>i+1?args[i+1]:DynValue.Nil,Key);
        }));
        table.Set("GetAsync",DynValue.NewCallback((_,args)=>
        {
            var i=Args(args,1,2);
            if(args.Count>i+1&&!args[i+1].IsNil() && ReadLiveInstance(args[i+1]) is not {Type:"DataStoreGetOptions"})
                throw new ScriptRuntimeException("Expected live DataStoreGetOptions.");
            var key=Key(args[i]);
            ConsumeLocalStoreBudget("OrderedRead");
            return OrderedStoreTuple(LocalDataAccess(state=>(LocalDataStoreFile.Latest(state,key),false)));
        }));
        table.Set("SetAsync",DynValue.NewCallback((_,args)=>
        {
            var i=Args(args,2,2);
            var key=Key(args[i]);
            var number=ExactStoreInteger(args[i+1]);
            ConsumeLocalStoreBudget("OrderedWrite");
            LocalDataAccess(state=>(SaveLocalOrderedValue(state,key,number),true));
            return DynValue.Nil;
        }));
        table.Set("IncrementAsync",DynValue.NewCallback((_,args)=>
        {
            var i=Args(args,1,2);
            var key=Key(args[i]);
            var delta=args.Count>i+1&&!args[i+1].IsNil()?ExactStoreInteger(args[i+1]):1;
            ConsumeLocalStoreBudget("OrderedWrite");
            var version=LocalDataAccess(state=>
            {
                var old=OrderedStoreValue(LocalDataStoreFile.Latest(state,key));
                var number=(old.IsNil()?0:old.Number)+delta;
                if(Math.Abs(number)>9007199254740991d) throw new ScriptRuntimeException("Ordered store integer would lose precision.");
                return(SaveLocalOrderedValue(state,key,number),true);
            });
            return OrderedStoreTuple(version);
        }));
        table.Set("RemoveAsync",DynValue.NewCallback((_,args)=>
        {
            var i=Args(args,1,1);
            var key=Key(args[i]);
            ConsumeLocalStoreBudget("OrderedRemove");
            var old=LocalDataAccess(state=>
            {
                var prior=LocalDataStoreFile.Latest(state,key);
                OrderedStoreValue(prior);
                return(prior,state.Remove(key));
            });
            return OrderedStoreTuple(old);
        }));
        table.Set("UpdateAsync",DynValue.NewCallback((context,args)=>
        {
            var i=Args(args,2,2);
            var key=Key(args[i]);
            if(args[i+1].Type!=DataType.Function) throw new ScriptRuntimeException("UpdateAsync expects a transform callback.");
            for(var attempt=0;attempt<8;attempt++)
            {
                ConsumeLocalStoreBudget("OrderedRead");
                var old=LocalDataAccess(state=>(LocalDataStoreFile.Latest(state,key),false));
                var result=context.Call(args[i+1],OrderedStoreValue(old),DynValue.Nil);
                var values=result.Type==DataType.Tuple?result.Tuple:[result];
                if(values.Length==0 || values[0].IsNil()) return OrderedStoreTuple(null);
                if(values.Skip(1).Any(value=>!value.IsNil())) throw new ScriptRuntimeException("Ordered stores do not support metadata or user IDs.");
                var number=ExactStoreInteger(values[0]);
                ConsumeLocalStoreBudget("OrderedWrite");
                var inserted=LocalDataAccess(state=>
                {
                    if(LocalDataStoreFile.Latest(state,key)?.Id!=old?.Id) return((LocalDataStoreVersion?)null,false);
                    return(SaveLocalOrderedValue(state,key,number),true);
                });
                if(inserted is not null) return OrderedStoreTuple(inserted);
            }
            throw new ScriptRuntimeException("Local ordered store update retry limit reached.");
        }));
        table.Set("GetSortedAsync",DynValue.NewCallback((_,args)=>
        {
            var i=Args(args,1,4);
            if(args[i].Type!=DataType.Boolean) throw new ScriptRuntimeException("GetSortedAsync expects an ascending boolean.");
            var pageSize=args.Count>i+1&&!args[i+1].IsNil()?ExactStoreInteger(args[i+1]):50;
            var min=args.Count>i+2&&!args[i+2].IsNil()?ExactStoreInteger(args[i+2]):double.MinValue;
            var max=args.Count>i+3&&!args[i+3].IsNil()?ExactStoreInteger(args[i+3]):double.MaxValue;
            if(pageSize<1 || pageSize>100 || min>max)
                throw new ScriptRuntimeException("Invalid ordered store page size or numeric range.");
            var prefix=JsonSerializer.Serialize(new[]{"ordered",name,scope})[..^1]+",";
            ConsumeLocalStoreBudget("OrderedList");
            var entries=LocalDataAccess(state=>
            {
                var selected=new List<(string Key,double Value)>();
                foreach(var pair in state.Where(pair=>pair.Key.StartsWith(prefix,StringComparison.Ordinal)))
                {
                    var path=JsonSerializer.Deserialize<string[]>(pair.Key);
                    if(path is not {Length:4} || path[0]!="ordered" || path[1]!=name || path[2]!=scope)
                        throw new ScriptRuntimeException("Invalid local ordered store key.");
                    var value=OrderedStoreValue(pair.Value.LastOrDefault());
                    if(!value.IsNil() && value.Number>=min && value.Number<=max)
                        selected.Add((path[3],value.Number));
                }
                var ordered=args[i].Boolean?selected.OrderBy(item=>item.Value):selected.OrderByDescending(item=>item.Value);
                return(ordered.ThenBy(item=>item.Key,StringComparer.Ordinal).ToArray(),false);
            });
            return DynValue.NewTable(CreateLocalOrderedPages(entries,(int)pageSize));
        }));
        table.ReadOnly=true;
        return table;
    }

    private Table CreateLocalOrderedPages((string Key,double Value)[] entries,int count)
    {
        var table=LocalMemoryQueueObject("DataStorePages","DataStorePages");
        var offset=0;
        bool Finished()=>offset+count>=entries.Length;
        table.Set("IsA",DynValue.NewCallback((_,args)=>
        {
            var i=GetServiceMethodArgumentIndex(table,args);
            return DynValue.NewBoolean(args.Count==i+1 && args[i].Type==DataType.String
                && args[i].String is "Object" or "Instance" or "Pages" or "DataStorePages");
        }));
        table.Set("IsFinished",DynValue.NewBoolean(Finished()));
        table.Set("GetCurrentPage",DynValue.NewCallback((_,args)=>
        {
            RequireLocalDataStoreServer();
            if(args.Count!=GetServiceMethodArgumentIndex(table,args)) throw new ScriptRuntimeException("GetCurrentPage expects no arguments.");
            var page=new Table(script);
            for(var j=offset;j<Math.Min(offset+count,entries.Length);j++)
            {
                var entry=new Table(script);
                entry.Set("key",DynValue.NewString(entries[j].Key));
                entry.Set("value",DynValue.NewNumber(entries[j].Value));
                page.Set(j-offset+1,DynValue.NewTable(entry));
            }
            return DynValue.NewTable(page);
        }));
        table.Set("AdvanceToNextPageAsync",DynValue.NewCallback((_,args)=>
        {
            RequireLocalDataStoreServer();
            if(args.Count!=GetServiceMethodArgumentIndex(table,args) || Finished())
                throw new ScriptRuntimeException("No next ordered store page.");
            ConsumeLocalStoreBudget("OrderedList");
            offset+=count;
            table.ReadOnly=false;
            table.Set("IsFinished",DynValue.NewBoolean(Finished()));
            table.ReadOnly=true;
            return DynValue.Nil;
        }));
        table.ReadOnly=true;
        return table;
    }
}

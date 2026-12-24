using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private DynValue ReadLocalOrderedBatch(DynValue keys,DynValue options,Func<DynValue,string> keyFor)
    {
        if(keys.Type!=DataType.Table || runtimeTypeTags.TryGetValue(keys.Table,out _))
            throw new ScriptRuntimeException("BatchGetAsync expects a dense array of key strings.");
        if(!options.IsNil() && (options.Type!=DataType.Table || runtimeTypeTags.TryGetValue(options.Table,out _)))
            throw new ScriptRuntimeException("BatchGetAsync options must be a dictionary or nil.");
        var pairs=keys.Table.Pairs.Take(101).ToArray();
        if(pairs.Length is <1 or >100 || pairs.Any(pair=>pair.Key.Type!=DataType.Number
            || !double.IsFinite(pair.Key.Number) || pair.Key.Number!=Math.Truncate(pair.Key.Number)
            || pair.Key.Number<1 || pair.Key.Number>pairs.Length || pair.Value.Type!=DataType.String))
            throw new ScriptRuntimeException("BatchGetAsync expects a dense array of 1 to 100 key strings.");
        var requested=pairs.OrderBy(pair=>pair.Key.Number).Select(pair=>(Name:pair.Value.String,Path:keyFor(pair.Value)))
            .DistinctBy(item=>item.Name,StringComparer.Ordinal).ToArray();
        ConsumeLocalStoreBudget("OrderedRead");
        var values=LocalDataAccess(state=>
        {
            var present=new List<(string Name,double Value)>();
            foreach(var item in requested)
            {
                var value=OrderedStoreValue(LocalDataStoreFile.Latest(state,item.Path));
                if(!value.IsNil()) present.Add((item.Name,value.Number));
            }
            return(present.ToArray(),false);
        });
        var result=new Table(script);
        foreach(var (name,value) in values)
        {
            var entry=new Table(script);
            entry.Set("value",DynValue.NewNumber(value));
            result.Set(name,DynValue.NewTable(entry));
        }
        return DynValue.NewTable(result);
    }
}

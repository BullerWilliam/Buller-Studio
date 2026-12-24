using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private sealed record LocalVersionListingEntry(string Id,long Written,bool Deleted,int Order);

    private void InstallLocalDataStoreVersions(Table store,Func<DynValue,string> keyFor)
    {
        store.Set("ListVersionsAsync",DynValue.NewCallback((_,args) =>
        {
            RequireLocalDataStoreServer();
            var i=GetServiceMethodArgumentIndex(store,args);
            if(args.Count<i+1 || args.Count>i+5) throw new ScriptRuntimeException("ListVersionsAsync expects key and optional sort direction, minDate, maxDate and pageSize.");
            var key=keyFor(args[i]);
            var ascending=true;
            if(args.Count>i+1&&!args[i+1].IsNil())
            {
                if(args[i+1].Type!=DataType.String || args[i+1].String is not ("Ascending" or "Descending"))
                    throw new ScriptRuntimeException("ListVersionsAsync expects Enum.SortDirection.");
                ascending=args[i+1].String=="Ascending";
            }
            double OptionalInteger(int offset)=>args.Count>i+offset&&!args[i+offset].IsNil()?ExactStoreInteger(args[i+offset]):0;
            var min=OptionalInteger(2);
            var max=OptionalInteger(3);
            var size=OptionalInteger(4);
            if(min<0 || max<0 || (max!=0 && min>max) || size<0 || size>1024)
                throw new ScriptRuntimeException("Invalid local version listing date range or page size (0 to 1024).");
            if(size==0) size=1024;
            ConsumeLocalStoreBudget("StandardList");
            var entries=LocalDataAccess(state =>
            {
                if(!state.TryGetValue(key,out var versions)) return(Array.Empty<LocalVersionListingEntry>(),false);
                var selected=versions.Select((version,index)=>new LocalVersionListingEntry(version.Id,version.Updated,version.Deleted,index))
                    .Where(version=>(min==0 || version.Written>=min) && (max==0 || version.Written<=max));
                var ordered=ascending?selected.OrderBy(version=>version.Written).ThenBy(version=>version.Order)
                    :selected.OrderByDescending(version=>version.Written).ThenByDescending(version=>version.Order);
                return(ordered.ToArray(),false);
            });
            return DynValue.NewTable(CreateLocalVersionPages(entries,(int)size));
        }));
    }

    private Table CreateLocalVersionPages(LocalVersionListingEntry[] entries,int size)
    {
        var table=LocalMemoryQueueObject("DataStoreVersionPages","DataStoreVersionPages");
        var offset=0;
        bool Finished()=>offset+size>=entries.Length;
        table.Set("IsA",DynValue.NewCallback((_,args) =>
        {
            var i=GetServiceMethodArgumentIndex(table,args);
            return DynValue.NewBoolean(args.Count==i+1 && args[i].Type==DataType.String
                && args[i].String is "Object" or "Instance" or "Pages" or "DataStoreVersionPages");
        }));
        table.Set("IsFinished",DynValue.NewBoolean(Finished()));
        table.Set("GetCurrentPage",DynValue.NewCallback((_,args) =>
        {
            RequireLocalDataStoreServer();
            if(args.Count!=GetServiceMethodArgumentIndex(table,args)) throw new ScriptRuntimeException("GetCurrentPage expects no arguments.");
            var page=new Table(script);
            for(var j=offset;j<Math.Min(offset+size,entries.Length);j++)
            {
                var version=entries[j];
                var info=LocalMemoryQueueObject("DataStoreObjectVersionInfo","DataStoreObjectVersionInfo");
                info.Set("Version",DynValue.NewString(version.Id));
                info.Set("CreatedTime",DynValue.NewNumber(version.Written));
                info.Set("IsDeleted",DynValue.NewBoolean(version.Deleted));
                info.Set("IsA",DynValue.NewCallback((_,typeArgs) =>
                {
                    var i=GetServiceMethodArgumentIndex(info,typeArgs);
                    return DynValue.NewBoolean(typeArgs.Count==i+1 && typeArgs[i].Type==DataType.String
                        && typeArgs[i].String is "Object" or "Instance" or "DataStoreObjectVersionInfo");
                }));
                info.ReadOnly=true;
                page.Set(j-offset+1,DynValue.NewTable(info));
            }
            return DynValue.NewTable(page);
        }));
        table.Set("AdvanceToNextPageAsync",DynValue.NewCallback((_,args) =>
        {
            RequireLocalDataStoreServer();
            if(args.Count!=GetServiceMethodArgumentIndex(table,args) || Finished()) throw new ScriptRuntimeException("No next local version listing page.");
            ConsumeLocalStoreBudget("StandardList");
            offset+=size;
            table.ReadOnly=false;
            table.Set("IsFinished",DynValue.NewBoolean(Finished()));
            table.ReadOnly=true;
            return DynValue.Nil;
        }));
        table.ReadOnly=true;
        return table;
    }
}

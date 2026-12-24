using System.Text;
using System.Text.Json;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private sealed record LocalStoreListingEntry(string Name,long Created,long Updated);

    private void InstallLocalDataStoreListing(Table service)
    {
        service.Set("ListDataStoresAsync", DynValue.NewCallback((_, args) =>
        {
            RequireLocalDataStoreServer();
            var i = GetServiceMethodArgumentIndex(service, args);
            if (args.Count > i + 3) throw new ScriptRuntimeException("ListDataStoresAsync expects optional prefix, page size and cursor.");
            string TextArgument(int offset, int maximum)
            {
                if (args.Count <= i + offset || args[i + offset].IsNil()) return "";
                var value = args[i + offset];
                if (value.Type != DataType.String || Encoding.UTF8.GetByteCount(value.String) > maximum)
                    throw new ScriptRuntimeException("Invalid local data store listing text argument.");
                return value.String;
            }
            var prefix = TextArgument(0,128);
            var size = args.Count > i+1 && !args[i+1].IsNil() ? ExactStoreInteger(args[i+1]) : 0;
            if (size < 0 || size > 100) throw new ScriptRuntimeException("Local data store listing page size must be 0 to 100.");
            if (size == 0) size = 32;
            var cursor = TextArgument(2, 4096);
            var after = DecodeLocalStoreCursor(prefix, cursor);
            return DynValue.NewTable(CreateLocalStoreListingPages(prefix, (int)size, after));
        }));
    }

    private static string EncodeLocalStoreCursor(string prefix,string lastName) =>
        "local1:" + Convert.ToBase64String(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new[]{prefix,lastName})));

    private static string DecodeLocalStoreCursor(string prefix,string cursor)
    {
        if (cursor.Length == 0) return "";
        try
        {
            if (!cursor.StartsWith("local1:",StringComparison.Ordinal)) throw new FormatException();
            var value = JsonSerializer.Deserialize<string[]>(Convert.FromBase64String(cursor[7..]));
            if (value is not {Length:2} || value[0] != prefix || string.IsNullOrEmpty(value[1])
                || !value[1].StartsWith(prefix,StringComparison.Ordinal) || Encoding.UTF8.GetByteCount(value[1]) > 128
                || EncodeLocalStoreCursor(prefix,value[1]) != cursor) throw new FormatException();
            return value[1];
        }
        catch (Exception ex) when (ex is FormatException or JsonException)
        { throw new ScriptRuntimeException("Invalid local data store listing cursor."); }
    }

    private LocalStoreListingEntry[] ReadLocalStoreListing(string prefix,string after,int size)
    {
        ConsumeLocalStoreBudget("StandardList");
        return LocalDataAccess(state =>
        {
            var entries = new Dictionary<string,LocalStoreListingEntry>(StringComparer.Ordinal);
            foreach (var (key, versions) in state)
            {
                var path = JsonSerializer.Deserialize<string[]>(key);
                if (path is { Length:4 } && path[0] == "ordered" || IsLocalGlobalStorePath(path)) continue;
                if (path is not { Length:3 } || path.Any(string.IsNullOrEmpty))
                    throw new ScriptRuntimeException("Invalid local data store key structure.");
                var name = path[0];
                if (!name.StartsWith(prefix,StringComparison.Ordinal) || StringComparer.Ordinal.Compare(name,after) <= 0) continue;
                var created = versions.Min(version=>version.Created);
                var updated = versions.Max(version=>version.Updated);
                if (entries.TryGetValue(name,out var old))
                {
                    created = Math.Min(created,old.Created);
                    updated = Math.Max(updated,old.Updated);
                }
                entries[name] = new(name,created,updated);
            }
            return (entries.Values.OrderBy(entry=>entry.Name,StringComparer.Ordinal).Take(size+1).ToArray(),false);
        });
    }

    private Table CreateLocalStoreListingPages(string prefix,int size,string after)
    {
        var table = LocalMemoryQueueObject("DataStoreListingPages","DataStoreListingPages");
        var entries = ReadLocalStoreListing(prefix,after,size);
        bool Finished() => entries.Length <= size;
        void UpdatePageProperties()
        {
            table.ReadOnly = false;
            table.Set("IsFinished",DynValue.NewBoolean(Finished()));
            table.Set("Cursor",DynValue.NewString(Finished()?"":EncodeLocalStoreCursor(prefix,entries[size-1].Name)));
            table.ReadOnly = true;
        }
        table.Set("IsA",DynValue.NewCallback((_,args) =>
        {
            var i = GetServiceMethodArgumentIndex(table,args);
            return DynValue.NewBoolean(args.Count==i+1 && args[i].Type==DataType.String
                && args[i].String is "Object" or "Instance" or "Pages" or "DataStoreListingPages");
        }));
        table.Set("GetCurrentPage",DynValue.NewCallback((_,args) =>
        {
            RequireLocalDataStoreServer();
            if (args.Count!=GetServiceMethodArgumentIndex(table,args)) throw new ScriptRuntimeException("GetCurrentPage expects no arguments.");
            var page = new Table(script);
            for (var j=0;j<Math.Min(size,entries.Length);j++)
            {
                var entry = entries[j];
                var info = LocalMemoryQueueObject("DataStoreInfo",entry.Name);
                info.Set("DataStoreName",DynValue.NewString(entry.Name));
                info.Set("CreatedTime",DynValue.NewNumber(entry.Created));
                info.Set("UpdatedTime",DynValue.NewNumber(entry.Updated));
                info.Set("IsA",DynValue.NewCallback((_,typeArgs) =>
                {
                    var i=GetServiceMethodArgumentIndex(info,typeArgs);
                    return DynValue.NewBoolean(typeArgs.Count==i+1 && typeArgs[i].Type==DataType.String
                        && typeArgs[i].String is "Object" or "Instance" or "DataStoreInfo");
                }));
                info.ReadOnly = true;
                page.Set(j+1,DynValue.NewTable(info));
            }
            return DynValue.NewTable(page);
        }));
        table.Set("AdvanceToNextPageAsync",DynValue.NewCallback((_,args) =>
        {
            RequireLocalDataStoreServer();
            if (args.Count!=GetServiceMethodArgumentIndex(table,args) || Finished()) throw new ScriptRuntimeException("No next local data store listing page.");
            entries = ReadLocalStoreListing(prefix,entries[size-1].Name,size);
            UpdatePageProperties();
            return DynValue.Nil;
        }));
        UpdatePageProperties();
        return table;
    }
}

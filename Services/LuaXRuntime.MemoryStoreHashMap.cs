using System.Text;
using System.Text.Json;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private sealed record LocalMemoryHashValue(string Json, double Expires);
    private readonly Dictionary<string, Dictionary<string, LocalMemoryHashValue>> localMemoryHashMaps = new(StringComparer.Ordinal);

    private void InstallLocalMemoryHashMaps(Table service)
    {
        service.Set("GetHashMap", DynValue.NewCallback((_, args) =>
        {
            var i = GetServiceMethodArgumentIndex(service, args);
            if (args.Count != i + 1) throw new ScriptRuntimeException("GetHashMap expects a name.");
            var name = HashMapKey(args[i]);
            if (!localMemoryHashMaps.ContainsKey(name))
            {
                if (localMemoryHashMaps.Count >= 128) throw new ScriptRuntimeException("Local hash map name limit reached.");
                localMemoryHashMaps.Add(name, new(StringComparer.Ordinal));
            }
            return DynValue.NewTable(CreateLocalMemoryHashMap(name));
        }));
    }

    private static string HashMapKey(DynValue value)
    {
        if (value.Type != DataType.String || string.IsNullOrEmpty(value.String) || Encoding.UTF8.GetByteCount(value.String) > 128)
            throw new ScriptRuntimeException("Hash map names and keys must be nonempty strings of at most 128 UTF-8 bytes.");
        return value.String;
    }

    private Dictionary<string, LocalMemoryHashValue> HashMapEntries(string name)
    {
        if (!localMemoryHashMaps.TryGetValue(name, out var map)) throw new ScriptRuntimeException("Local hash map no longer exists.");
        foreach (var key in map.Where(pair => pair.Value.Expires <= simulationTime).Select(pair => pair.Key).ToArray())
            map.Remove(key);
        return map;
    }

    private DynValue DecodeHashMapValue(LocalMemoryHashValue? value)
    {
        if (value is null) return DynValue.Nil;
        using var document = JsonDocument.Parse(value.Json);
        return JsonElementToDynValue(document.RootElement);
    }

    private bool SetHashMapValue(string name, string key, DynValue value, double expiration)
    {
        var json = EncodeLocalMemoryValue(value);
        foreach (var mapName in localMemoryHashMaps.Keys) HashMapEntries(mapName);
        var map = HashMapEntries(name);
        var existed = map.ContainsKey(key);
        if (!existed && localMemoryHashMaps.Values.Sum(x => x.Count) >= 512)
            throw new ScriptRuntimeException("Local hash map item limit reached.");
        map[key] = new LocalMemoryHashValue(json, simulationTime + expiration);
        return existed;
    }

    private Table CreateLocalMemoryHashMap(string name)
    {
        var table = LocalMemoryQueueObject("MemoryStoreHashMap", name);
        table.Set("GetAsync", DynValue.NewCallback((_, args) =>
        {
            var i = GetServiceMethodArgumentIndex(table, args);
            if (args.Count != i + 1) throw new ScriptRuntimeException("GetAsync expects a key.");
            return DecodeHashMapValue(HashMapEntries(name).GetValueOrDefault(HashMapKey(args[i])));
        }));
        table.Set("SetAsync", DynValue.NewCallback((_, args) =>
        {
            var i = GetServiceMethodArgumentIndex(table, args);
            if (args.Count != i + 3) throw new ScriptRuntimeException("SetAsync expects a key, value, and expiration.");
            return DynValue.NewBoolean(SetHashMapValue(name, HashMapKey(args[i]), args[i+1], QueueNumber(args[i+2], "expiration", double.Epsilon, 3888000)));
        }));
        table.Set("RemoveAsync", DynValue.NewCallback((_, args) =>
        {
            var i = GetServiceMethodArgumentIndex(table, args);
            if (args.Count != i + 1) throw new ScriptRuntimeException("RemoveAsync expects a key.");
            HashMapEntries(name).Remove(HashMapKey(args[i]));
            return DynValue.Nil;
        }));
        table.Set("UpdateAsync", DynValue.NewCallback((context, args) =>
        {
            var i = GetServiceMethodArgumentIndex(table, args);
            if (args.Count != i + 3 || args[i+1].Type is not (DataType.Function or DataType.ClrFunction))
                throw new ScriptRuntimeException("UpdateAsync expects a key, transform function, and expiration.");
            var key = HashMapKey(args[i]);
            var expiration = QueueNumber(args[i+2], "expiration", double.Epsilon, 3888000);
            for (var attempt = 0; attempt < 8; attempt++)
            {
                var old = HashMapEntries(name).GetValueOrDefault(key);
                var value = context.Call(args[i+1], DecodeHashMapValue(old)).ToScalar();
                if (value.IsNil()) return DynValue.Nil;
                if (!ReferenceEquals(old, HashMapEntries(name).GetValueOrDefault(key))) continue;
                SetHashMapValue(name, key, value, expiration);
                return DecodeHashMapValue(HashMapEntries(name)[key]);
            }
            throw new ScriptRuntimeException("Local hash map update retry limit reached.");
        }));
        table.Set("ListItemsAsync", DynValue.NewCallback((_, args) =>
        {
            var i = GetServiceMethodArgumentIndex(table, args);
            if (args.Count != i + 1) throw new ScriptRuntimeException("ListItemsAsync expects a page size.");
            var n = QueueNumber(args[i], "page size", 1, 200);
            if (n != Math.Truncate(n)) throw new ScriptRuntimeException("Page size must be an integer.");
            return DynValue.NewTable(CreateLocalHashMapPages(HashMapEntries(name).ToArray(), (int)n));
        }));
        table.ReadOnly = true;
        return table;
    }

    private Table CreateLocalHashMapPages(KeyValuePair<string, LocalMemoryHashValue>[] snapshot, int count)
    {
        var table = LocalMemoryQueueObject("MemoryStoreHashMapPages", "MemoryStoreHashMapPages");
        var offset = 0;
        bool Finished() => offset + count >= snapshot.Length;
        table.Set("IsFinished", DynValue.NewBoolean(Finished()));
        table.Set("IsA", DynValue.NewCallback((_, args) =>
        {
            var i = GetServiceMethodArgumentIndex(table, args);
            return DynValue.NewBoolean(args.Count == i + 1 && args[i].Type == DataType.String && args[i].String is "Instance" or "Pages" or "MemoryStoreHashMapPages");
        }));
        table.Set("GetCurrentPage", DynValue.NewCallback((_, args) =>
        {
            var i = GetServiceMethodArgumentIndex(table, args);
            if (args.Count != i) throw new ScriptRuntimeException("GetCurrentPage expects no arguments.");
            var page = new Table(script);
            for (var j = offset; j < Math.Min(offset+count, snapshot.Length); j++)
            {
                var entry = new Table(script);
                entry.Set("key", DynValue.NewString(snapshot[j].Key));
                entry.Set("value", DecodeHashMapValue(snapshot[j].Value));
                page.Set(j-offset+1, DynValue.NewTable(entry));
            }
            return DynValue.NewTable(page);
        }));
        table.Set("AdvanceToNextPageAsync", DynValue.NewCallback((_, args) =>
        {
            var i = GetServiceMethodArgumentIndex(table, args);
            if (args.Count != i || Finished()) throw new ScriptRuntimeException("No next hash map page.");
            offset += count;
            table.ReadOnly = false;
            table.Set("IsFinished", DynValue.NewBoolean(Finished()));
            table.ReadOnly = true;
            return DynValue.Nil;
        }));
        table.ReadOnly = true;
        return table;
    }
}

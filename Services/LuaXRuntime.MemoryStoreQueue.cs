using System.Text;
using System.Text.Json;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private readonly Dictionary<string, List<LocalMemoryQueueItem>> localMemoryQueues = new(StringComparer.Ordinal);

    private sealed class LocalMemoryQueueItem(string json, double priority, double expires)
    {
        public string Json { get; } = json;
        public double Priority { get; } = priority;
        public double Expires { get; } = expires;
        public double InvisibleUntil { get; set; }
        public string? Receipt { get; set; }
    }

    private Table CreateLocalMemoryStoreService()
    {
        var service = LocalMemoryQueueObject("MemoryStoreService", "MemoryStoreService");
        service.Set("GetQueue", DynValue.NewCallback((_, args) =>
        {
            var i = GetServiceMethodArgumentIndex(service, args);
            if (args.Count < i + 1 || args.Count > i + 2 || args[i].Type != DataType.String
                || string.IsNullOrEmpty(args[i].String) || Encoding.UTF8.GetByteCount(args[i].String) > 128)
                throw new ScriptRuntimeException("GetQueue expects a nonempty queue name of at most 128 UTF-8 bytes.");
            var duration = args.Count == i + 2 ? QueueNumber(args[i + 1], "invisibilityTimeout", double.Epsilon, 43200) : 30;
            var name = args[i].String;
            if (!localMemoryQueues.ContainsKey(name))
            {
                if (localMemoryQueues.Count >= 128) throw new ScriptRuntimeException("Local queue name limit reached.");
                localMemoryQueues.Add(name, []);
            }
            return DynValue.NewTable(CreateLocalMemoryQueue(name, duration));
        }));
        InstallLocalMemoryHashMaps(service);
        InstallLocalMemorySortedMaps(service);
        InstallLocalMemoryDistributedCounters(service);
        service.ReadOnly = true;
        return service;
    }

    private Table LocalMemoryQueueObject(string type, string name)
    {
        var table = new Table(script);
        runtimeTypeTags.Add(table, new LuaXTypeTag(type));
        table.Set("Name", DynValue.NewString(name));
        table.Set("ClassName", DynValue.NewString(type));
        table.Set("IsA", DynValue.NewCallback((_, args) =>
        {
            var i = GetServiceMethodArgumentIndex(table, args);
            return DynValue.NewBoolean(args.Count == i + 1 && args[i].Type == DataType.String && (args[i].String == type || args[i].String == "Instance"));
        }));
        return table;
    }

    private Table CreateLocalMemoryQueue(string name, double invisibility)
    {
        var queue = LocalMemoryQueueObject("MemoryStoreQueue", name);
        List<LocalMemoryQueueItem> Items()
        {
            if (!localMemoryQueues.TryGetValue(name, out var items)) throw new ScriptRuntimeException("Local queue no longer exists.");
            items.RemoveAll(item => item.Expires <= simulationTime);
            foreach (var item in items)
                if (item.InvisibleUntil <= simulationTime) item.Receipt = null;
            return items;
        }
        queue.Set("AddAsync", DynValue.NewCallback((_, args) =>
        {
            var i = GetServiceMethodArgumentIndex(queue, args);
            if (args.Count < i + 2 || args.Count > i + 3) throw new ScriptRuntimeException("AddAsync expects a value, expiration, and optional priority.");
            var expiration = QueueNumber(args[i + 1], "expiration", double.Epsilon, 3888000);
            var priority = args.Count == i + 3 ? QueueNumber(args[i + 2], "priority", double.MinValue, double.MaxValue) : 0;
            var json = EncodeLocalMemoryValue(args[i]);
            var items = Items();
            foreach (var list in localMemoryQueues.Values) list.RemoveAll(item => item.Expires <= simulationTime);
            if (localMemoryQueues.Values.Sum(list => list.Count) >= 512) throw new ScriptRuntimeException("Local memory queue item limit reached.");
            items.Add(new LocalMemoryQueueItem(json, priority, simulationTime + expiration));
            return DynValue.Nil;
        }));
        queue.Set("GetSizeAsync", DynValue.NewCallback((_, args) =>
        {
            var i = GetServiceMethodArgumentIndex(queue, args);
            var exclude = OptionalQueueBoolean(args, i);
            var items = Items();
            return DynValue.NewNumber(exclude ? items.Count(item => item.Receipt is null) : items.Count);
        }));
        queue.Set("ReadAsync", DynValue.NewCallback((_, args) =>
        {
            var i = GetServiceMethodArgumentIndex(queue, args);
            if (args.Count < i + 1 || args.Count > i + 3) throw new ScriptRuntimeException("ReadAsync expects a count, optional allOrNothing, and waitTimeout.");
            var count = QueueNumber(args[i], "count", 1, 100);
            if (count != Math.Truncate(count)) throw new ScriptRuntimeException("ReadAsync count must be an integer.");
            var allOrNothing = args.Count > i + 1 && QueueBoolean(args[i + 1]);
            var timeout = args.Count > i + 2 ? QueueNumber(args[i + 2], "waitTimeout", -1, 3888000) : -1;
            if (timeout < 0 && timeout != -1) throw new ScriptRuntimeException("ReadAsync waitTimeout must be -1 or nonnegative.");
            var selected = Items().Where(item => item.Receipt is null).OrderByDescending(item => item.Priority).Take((int)count).ToArray();
            if (selected.Length < count && timeout != 0) throw new ScriptRuntimeException("Local MemoryStoreQueue does not support waiting for unavailable items; pass waitTimeout=0.");
            var array = new Table(script);
            if (selected.Length == 0 || allOrNothing && selected.Length < count)
                return DynValue.NewTuple(DynValue.NewTable(array), DynValue.Nil);
            var receipt = Guid.NewGuid().ToString("N");
            for (var n = 0; n < selected.Length; n++)
            {
                using var document = JsonDocument.Parse(selected[n].Json);
                array.Set(n + 1, JsonElementToDynValue(document.RootElement));
            }
            foreach (var item in selected)
            {
                item.Receipt = receipt;
                item.InvisibleUntil = simulationTime + invisibility;
            }
            return DynValue.NewTuple(DynValue.NewTable(array), DynValue.NewString(receipt));
        }));
        queue.Set("RemoveAsync", DynValue.NewCallback((_, args) =>
        {
            var i = GetServiceMethodArgumentIndex(queue, args);
            if (args.Count != i + 1 || args[i].Type != DataType.String) throw new ScriptRuntimeException("RemoveAsync expects a read receipt.");
            Items().RemoveAll(item => item.Receipt == args[i].String);
            return DynValue.Nil;
        }));
        queue.ReadOnly = true;
        return queue;
    }

    private static double QueueNumber(DynValue v, string argument, double min, double max)
    {
        if (v.Type != DataType.Number || !double.IsFinite(v.Number) || v.Number < min || v.Number > max)
            throw new ScriptRuntimeException("Invalid local MemoryStoreQueue " + argument + ".");
        return v.Number;
    }

    private static bool QueueBoolean(DynValue v)
    {
        if (v.Type != DataType.Boolean) throw new ScriptRuntimeException("Expected a boolean queue option.");
        return v.Boolean;
    }

    private static bool OptionalQueueBoolean(CallbackArguments args, int i)
    {
        if (args.Count > i + 1) throw new ScriptRuntimeException("GetSizeAsync expects an optional boolean.");
        return args.Count == i + 1 && QueueBoolean(args[i]);
    }

    private string EncodeLocalMemoryValue(DynValue value)
    {
        var ancestors = new HashSet<Table>(ReferenceEqualityComparer.Instance);
        var count = 0;
        var bytes = 0;
        void Validate(DynValue item, int depth)
        {
            if (++count > 2048 || depth > 32) throw new ScriptRuntimeException("Local queue value is too complex.");
            if (item.Type is DataType.Boolean || item.Type == DataType.Number && double.IsFinite(item.Number)) return;
            if (item.Type == DataType.String)
            {
                bytes += Encoding.UTF8.GetByteCount(item.String);
                if (bytes > 32768) throw new ScriptRuntimeException("Local queue value exceeds 32 KiB.");
                return;
            }
            if (item.Type != DataType.Table || runtimeTypeTags.TryGetValue(item.Table, out _) || !ancestors.Add(item.Table))
                throw new ScriptRuntimeException("Local queue values must be acyclic JSON-compatible data.");
            var pairs = item.Table.Pairs.Take(2049).ToArray();
            if (pairs.Length > 2048) throw new ScriptRuntimeException("Local queue value is too complex.");
            if (pairs.All(pair => pair.Key.Type == DataType.String))
            {
                foreach (var pair in pairs)
                {
                    Validate(pair.Key, depth + 1);
                    Validate(pair.Value, depth + 1);
                }
            }
            else
            {
                if (!pairs.All(pair => pair.Key.Type == DataType.Number && pair.Key.Number >= 1 && pair.Key.Number <= pairs.Length && pair.Key.Number == Math.Truncate(pair.Key.Number)))
                    throw new ScriptRuntimeException("Local queue arrays must be dense and dictionaries string-keyed.");
                foreach (var pair in pairs) Validate(pair.Value, depth + 1);
            }
            ancestors.Remove(item.Table);
        }
        Validate(value, 0);
        var json = JsonSerializer.Serialize(ToJsonNode(value, new HashSet<Table>(ReferenceEqualityComparer.Instance), 0));
        if (Encoding.UTF8.GetByteCount(json) > 32768) throw new ScriptRuntimeException("Local queue value exceeds 32 KiB.");
        return json;
    }
}

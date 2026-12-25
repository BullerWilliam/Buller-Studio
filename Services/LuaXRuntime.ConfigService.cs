using System.Runtime.CompilerServices;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private readonly Dictionary<string, DynValue> localConfigTestingValues = new(StringComparer.Ordinal);
    private readonly List<WeakReference<LocalConfigSnapshot>> localConfigSnapshots = [];

    private sealed class LocalConfigSnapshot
    {
        internal readonly Table Table;
        internal readonly Dictionary<string, DynValue> Values;
        internal readonly Dictionary<string, List<BindableConnection>> Signals = new(StringComparer.Ordinal);
        internal readonly List<BindableConnection> UpdateSignals = [];
        internal bool Outdated;
        internal LocalConfigSnapshot(Table table, Dictionary<string, DynValue> values) { Table = table; Values = values; }
    }

    private Table CreateConfigService()
    {
        var service = new Table(script); runtimeTypeTags.Add(service, new LuaXTypeTag("ConfigService"));
        service.Set("Name", DynValue.NewString("ConfigService")); service.Set("ClassName", DynValue.NewString("ConfigService"));
        service.Set("SetTestingValue", DynValue.NewCallback((_, args) =>
        {
            EnsureConfigServer(); var index = GetServiceMethodArgumentIndex(service, args);
            if (args.Count != index + 2 || args[index].Type != DataType.String) throw new ScriptRuntimeException("ConfigService:SetTestingValue expects key and value.");
            var key = args[index].String;
            if(string.IsNullOrEmpty(key)||key.Length>128)throw new ScriptRuntimeException("Config key exceeds local limits.");
            if(!localConfigTestingValues.ContainsKey(key)&&localConfigTestingValues.Count>=1000)throw new ScriptRuntimeException("Local config key limit reached.");
            var value = CloneConfigValue(args[index + 1], new HashSet<Table>(ReferenceEqualityComparer.Instance));
            if (localConfigTestingValues.TryGetValue(key, out var old) && EquivalentConfigValue(old, value)) return DynValue.Nil;
            localConfigTestingValues[key] = value;
            foreach (var snapshot in LiveConfigSnapshots()) { snapshot.Outdated = true; FireConfigSignal(snapshot, null, DynValue.Nil); }
            return DynValue.Nil;
        }));
        service.Set("ClearTestingValue", DynValue.NewCallback((_, args) =>
        {
            EnsureConfigServer(); var index = GetServiceMethodArgumentIndex(service, args);
            if (args.Count != index + 1 || args[index].Type != DataType.String) throw new ScriptRuntimeException("ConfigService:ClearTestingValue expects a key.");
            if (!localConfigTestingValues.Remove(args[index].String)) return DynValue.Nil;
            foreach (var snapshot in LiveConfigSnapshots()) { snapshot.Outdated = true; FireConfigSignal(snapshot, null, DynValue.Nil); }
            return DynValue.Nil;
        }));
        service.Set("GetConfigAsync", DynValue.NewCallback((_, args) =>
        {
            EnsureConfigServer(); var index = GetServiceMethodArgumentIndex(service, args); if (args.Count != index) throw new ScriptRuntimeException("ConfigService:GetConfigAsync takes no arguments.");
            return DynValue.NewTable(CreateConfigSnapshot());
        }));
        service.Set("GetConfigForPlayerAsync", DynValue.NewCallback((_, args) =>
        {
            EnsureConfigServer(); var index = GetServiceMethodArgumentIndex(service, args);
            if (args.Count != index + 1 || ReadLiveInstance(args[index])?.Type != "Player") throw new ScriptRuntimeException("ConfigService:GetConfigForPlayerAsync expects a live Player.");
            return DynValue.NewTable(CreateConfigSnapshot());
        }));
        return service;
    }

    private IEnumerable<LocalConfigSnapshot> LiveConfigSnapshots()
    {
        localConfigSnapshots.RemoveAll(reference=>!reference.TryGetTarget(out _));
        foreach(var reference in localConfigSnapshots.ToArray())if(reference.TryGetTarget(out var snapshot))yield return snapshot;
    }

    private void EnsureConfigServer()
    {
        if (currentGameScript is null) throw new ScriptRuntimeException("ConfigService is server-only.");
        var node = FindScriptNode(currentGameScript.Id);
        if (node is not null && !IsServerScriptContext(node)) throw new ScriptRuntimeException("ConfigService is server-only.");
    }

    private Table CreateConfigSnapshot()
    {
        var table = new Table(script); runtimeTypeTags.Add(table, new LuaXTypeTag("ConfigSnapshot"));
        localConfigSnapshots.RemoveAll(reference=>!reference.TryGetTarget(out _));
        if(localConfigSnapshots.Count>=256)throw new ScriptRuntimeException("Local ConfigSnapshot live limit reached.");
        var values = localConfigTestingValues.ToDictionary(pair => pair.Key, pair => CloneConfigValue(pair.Value, new HashSet<Table>(ReferenceEqualityComparer.Instance)), StringComparer.Ordinal);
        var snapshot = new LocalConfigSnapshot(table, values); localConfigSnapshots.Add(new WeakReference<LocalConfigSnapshot>(snapshot));
        table.Set("Name", DynValue.NewString("ConfigSnapshot")); table.Set("ClassName", DynValue.NewString("ConfigSnapshot"));
        var meta = new Table(script); meta.Set("__index", DynValue.NewCallback((_, args) => args.Count == 2 && args[1].Type == DataType.String ? args[1].String switch { "Error" => DynValue.NewString("None"), "Outdated" => DynValue.NewBoolean(snapshot.Outdated), _ => DynValue.Nil } : DynValue.Nil));
        meta.Set("__newindex", DynValue.NewCallback((_, _) => throw new ScriptRuntimeException("ConfigSnapshot properties are read-only."))); meta.ReadOnly = true; table.MetaTable = meta; table.ReadOnly = true;
        table.Set("GetValue", DynValue.NewCallback((_, args) =>
        {
            EnsureConfigServer(); var index = SnapshotIndex(table, args); if (args.Count != index + 1 || args[index].Type != DataType.String) throw new ScriptRuntimeException("ConfigSnapshot:GetValue expects a key.");
            return snapshot.Values.TryGetValue(args[index].String, out var value) ? CloneConfigValue(value, new HashSet<Table>(ReferenceEqualityComparer.Instance)) : DynValue.Nil;
        }));
        table.Set("GetValueChangedSignal", DynValue.NewCallback((_, args) =>
        {
            EnsureConfigServer(); var index = SnapshotIndex(table, args); if (args.Count != index + 1 || args[index].Type != DataType.String) throw new ScriptRuntimeException("ConfigSnapshot:GetValueChangedSignal expects a key.");
            return DynValue.NewTable(CreateConfigSignal(snapshot, args[index].String));
        }));
        table.Set("UpdateAvailable", DynValue.NewTable(CreateConfigSignal(snapshot, null)));
        table.Set("Refresh", DynValue.NewCallback((_, args) =>
        {
            EnsureConfigServer(); var index = SnapshotIndex(table, args); if (args.Count != index) throw new ScriptRuntimeException("ConfigSnapshot:Refresh takes no arguments.");
            var changed = new HashSet<string>(snapshot.Values.Keys, StringComparer.Ordinal); foreach (var key in localConfigTestingValues.Keys) changed.Add(key);
            foreach (var key in changed)
            {
                var oldValue = snapshot.Values.TryGetValue(key, out var old) ? old : DynValue.Nil; var next = localConfigTestingValues.TryGetValue(key, out var value) ? value : DynValue.Nil;
                if (EquivalentConfigValue(oldValue, next)) continue;
                if (next.IsNil()) snapshot.Values.Remove(key); else snapshot.Values[key] = CloneConfigValue(next, new HashSet<Table>(ReferenceEqualityComparer.Instance));
                FireConfigSignal(snapshot, key, next.IsNil() ? DynValue.Nil : CloneConfigValue(next, new HashSet<Table>(ReferenceEqualityComparer.Instance)));
            }
            snapshot.Outdated = false; return DynValue.Nil;
        }));
        return table;
    }

    private static int SnapshotIndex(Table table, CallbackArguments args) => args.Count > 0 && args[0].Type == DataType.Table && ReferenceEquals(args[0].Table, table) ? 1 : 0;

    private Table CreateConfigSignal(LocalConfigSnapshot snapshot, string? key)
    {
        var signal = new Table(script); runtimeTypeTags.Add(signal, new LuaXTypeTag("RBXScriptSignal"));
        signal.Set("Connect", DynValue.NewCallback((_, args) =>
        {
            var index = args.Count > 0 && args[0].Type == DataType.Table && ReferenceEquals(args[0].Table, signal) ? 1 : 0;
            if (currentGameScript is not { } owner || args.Count != index + 1 || args[index].Type != DataType.Function) return DynValue.Nil;
            var connectionTable = new Table(script); runtimeTypeTags.Add(connectionTable, new LuaXTypeTag("RBXScriptConnection")); var connection = new BindableConnection(owner, args[index], connectionTable);
            connectionTable.Set("Connected", DynValue.True); connectionTable.Set("Disconnect", DynValue.NewCallback((_, _) => { connection.Disconnect(); (key is null ? snapshot.UpdateSignals : snapshot.Signals.GetValueOrDefault(key))?.Remove(connection); return DynValue.Nil; }));
            (key is null ? snapshot.UpdateSignals : snapshot.Signals.GetValueOrDefault(key) ?? (snapshot.Signals[key] = [])).Add(connection); return DynValue.NewTable(connectionTable);
        })); return signal;
    }

    private void FireConfigSignal(LocalConfigSnapshot snapshot, string? key, DynValue value)
    {
        var list = key is null ? snapshot.UpdateSignals : snapshot.Signals.GetValueOrDefault(key); if (list is null) return;
        foreach (var connection in list.ToArray()) if (connection.Connected && IsTaskOwnerActive(connection.Owner)) scheduledTasks.Add(new ScheduledTask(connection.Owner, script.CreateCoroutine(connection.Function), key is null ? [] : [CloneConfigValue(value,new HashSet<Table>(ReferenceEqualityComparer.Instance))], 0, true));
    }

    private sealed class ConfigCopyBudget { internal int Entries; internal long StringChars; }
    private DynValue CloneConfigValue(DynValue value, HashSet<Table> ancestors, int depth = 0,ConfigCopyBudget? budget=null)
    {
        budget??=new ConfigCopyBudget();
        if(++budget.Entries>10000)throw new ScriptRuntimeException("Config value exceeds local total entry limit.");
        if (depth > 32) throw new ScriptRuntimeException("Config value exceeds maximum nesting depth.");
        if (value.Type is DataType.Nil or DataType.Void) return DynValue.Nil;
        if (value.Type == DataType.Boolean) return DynValue.NewBoolean(value.Boolean);
        if (value.Type == DataType.Number) { if (!double.IsFinite(value.Number)) throw new ScriptRuntimeException("Config values require finite numbers."); return DynValue.NewNumber(value.Number); }
        if (value.Type == DataType.String) { if (value.String.Length > 100000 || (budget.StringChars+=value.String.Length)>1024*1024) throw new ScriptRuntimeException("Config string exceeds local limit."); return DynValue.NewString(value.String); }
        if (value.Type != DataType.Table || runtimeTypeTags.TryGetValue(value.Table, out _) || !ancestors.Add(value.Table)) throw new ScriptRuntimeException("Config values must be JSON-compatible and acyclic.");
        var pairs = value.Table.Pairs.ToArray(); if (pairs.Length > 10000) throw new ScriptRuntimeException("Config table exceeds local entry limit.");
        var numeric = pairs.Where(pair => pair.Key.Type == DataType.Number).ToArray(); var textual = pairs.Where(pair => pair.Key.Type == DataType.String).ToArray();
        if (numeric.Length + textual.Length != pairs.Length || numeric.Length > 0 && textual.Length > 0) throw new ScriptRuntimeException("Config tables cannot mix array and object keys.");
        if (numeric.Length > 0)
        {
            var indexes = numeric.Select(pair => pair.Key.Number).ToArray(); if (indexes.Any(index => !double.IsFinite(index) || index != Math.Truncate(index) || index < 1 || index > numeric.Length) || indexes.Distinct().Count() != numeric.Length) throw new ScriptRuntimeException("Config arrays must be dense positive-integer arrays.");
        }
        var clone = new Table(script);
        foreach (var pair in pairs) { if(pair.Key.Type==DataType.String && (budget.StringChars+=pair.Key.String.Length)>1024*1024)throw new ScriptRuntimeException("Config key exceeds local value size."); clone.Set(pair.Key, CloneConfigValue(pair.Value, ancestors, depth + 1,budget)); }
        ancestors.Remove(value.Table); return DynValue.NewTable(clone);
    }

    private static bool EquivalentConfigValue(DynValue a, DynValue b)
    {
        if (a.Type != b.Type) return false; if (a.Type is DataType.Nil or DataType.Void) return true; if (a.Type != DataType.Table) return a.Equals(b);
        return EquivalentConfigTable(a.Table, b.Table, new HashSet<(Table, Table)>(new TablePairComparer()));
    }
    private static bool EquivalentConfigTable(Table a, Table b, HashSet<(Table, Table)> seen)
    {
        if (!seen.Add((a, b))) return true;
        var ap = a.Pairs.ToArray(); var bp = b.Pairs.ToArray(); if (ap.Length != bp.Length) return false;
        foreach (var pair in ap)
        {
            var other=b.Get(pair.Key);
            if (other.IsNil() || !EquivalentConfigValue(pair.Value, other)) return false;
        }
        return true;
    }
    private sealed class TablePairComparer : IEqualityComparer<(Table, Table)> { public bool Equals((Table, Table) x, (Table, Table) y) => ReferenceEquals(x.Item1, y.Item1) && ReferenceEquals(x.Item2, y.Item2); public int GetHashCode((Table, Table) obj) => HashCode.Combine(RuntimeHelpers.GetHashCode(obj.Item1), RuntimeHelpers.GetHashCode(obj.Item2)); }
}

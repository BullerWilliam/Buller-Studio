using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private const long ExactLuaIntegerLimit = 9007199254740991;
    private sealed class LocalMemoryCounterState { internal long Value; internal double Expires; }
    private readonly Dictionary<string, LocalMemoryCounterState> localMemoryCounters = new(StringComparer.Ordinal);

    private void RequireLocalMemoryStoreServer()
    {
        if (currentGameScript is not { } owner || !IsTaskOwnerActive(owner) || IsClientScriptContext(FindScriptNode(owner.Id)))
            throw new ScriptRuntimeException("Local MemoryStore requires a server script.");
    }

    private LocalMemoryCounterState? CounterState(string name,bool create)
    {
        foreach (var expired in localMemoryCounters.Where(pair => pair.Value.Expires > 0 && pair.Value.Expires <= simulationTime).Select(pair => pair.Key).ToArray()) localMemoryCounters.Remove(expired);
        if (!localMemoryCounters.TryGetValue(name, out var state))
        {
            if(!create)return null;
            if (localMemoryCounters.Count >= 128) throw new ScriptRuntimeException("Local distributed counter active-name limit reached.");
            localMemoryCounters[name] = state = new LocalMemoryCounterState();
        }
        if (state.Expires > 0 && state.Expires <= simulationTime) { state.Value = 0; state.Expires = 0; }
        return state;
    }

    private void InstallLocalMemoryDistributedCounters(Table service)
    {
        service.Set("GetDistributedCounter", DynValue.NewCallback((_, args) =>
        {
            RequireLocalMemoryStoreServer();
            var i = GetServiceMethodArgumentIndex(service, args);
            if (args.Count != i + 1) throw new ScriptRuntimeException("GetDistributedCounter expects a name.");
            var name = HashMapKey(args[i]);
            return DynValue.NewTable(CreateLocalMemoryDistributedCounter(name));
        }));
    }

    private Table CreateLocalMemoryDistributedCounter(string name)
    {
        var counter = LocalMemoryQueueObject("MemoryStoreDistributedCounter", name);
        counter.Set("GetAsync", DynValue.NewCallback((_, args) =>
        {
            RequireLocalMemoryStoreServer();
            var i = GetServiceMethodArgumentIndex(counter, args); if (args.Count != i) throw new ScriptRuntimeException("GetAsync expects no arguments.");
            return DynValue.NewNumber(CounterState(name,false)?.Value ?? 0);
        }));
        counter.Set("IncrementAsync", DynValue.NewCallback((_, args) =>
        {
            RequireLocalMemoryStoreServer();
            var i = GetServiceMethodArgumentIndex(counter, args); if (args.Count != i + 2) throw new ScriptRuntimeException("IncrementAsync expects an integer delta and expiration.");
            var deltaValue = ExactStoreInteger(args[i]); if (deltaValue < -ExactLuaIntegerLimit || deltaValue > ExactLuaIntegerLimit) throw new ScriptRuntimeException("Distributed counter delta out of range.");
            var expirationValue = ExactStoreInteger(args[i + 1]); if (expirationValue < 1 || expirationValue > 3888000) throw new ScriptRuntimeException("Distributed counter expiration must be an integer from 1 to 3888000 seconds.");
            var delta = (long)deltaValue; var state = CounterState(name,true)!; if (delta > 0 && state.Value > ExactLuaIntegerLimit - delta || delta < 0 && state.Value < -ExactLuaIntegerLimit - delta) throw new ScriptRuntimeException("Distributed counter overflow.");
            state.Value += delta; state.Expires = simulationTime + expirationValue; return DynValue.NewNumber(state.Value);
        }));
        counter.ReadOnly = true; return counter;
    }
}

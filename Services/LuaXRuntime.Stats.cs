using System.Diagnostics;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private double localObservedPhysicsStepCost;

    private Table CreateLocalStatsService(Func<int> virtualRootCount)
    {
        var service = new Table(script);
        runtimeTypeTags.Add(service, new LuaXTypeTag("Stats"));
        service.Set("Name", DynValue.NewString("Stats"));
        service.Set("ClassName", DynValue.NewString("Stats"));
        service.Set("IsA", DynValue.NewCallback((_, args) =>
        {
            var i = GetServiceMethodArgumentIndex(service, args);
            return DynValue.NewBoolean(args.Count == i + 1 && args[i].Type == DataType.String && args[i].String is "Stats" or "Instance");
        }));
        service.Set("GetTotalMemoryUsageMb", DynValue.NewCallback((_, args) =>
        {
            if (args.Count != GetServiceMethodArgumentIndex(service, args))
                throw new ScriptRuntimeException("GetTotalMemoryUsageMb expects no arguments.");
            using var process = Process.GetCurrentProcess();
            return DynValue.NewNumber(process.WorkingSet64 / (1024d * 1024d));
        }));
        var meta = new Table(script);
        meta.Set("__index", DynValue.NewCallback((_, args) =>
        {
            if (args.Count != 2 || args[1].Type != DataType.String) return DynValue.Nil;
            return args[1].String switch
            {
                "InstanceCount" => DynValue.NewNumber(instances.Count + virtualRootCount() + 1),
                "PrimitivesCount" => DynValue.NewNumber(Parts.Count),
                "MovingPrimitivesCount" => DynValue.NewNumber(Parts.Count(part => !part.Anchored &&
                    (HasMotion(part.Velocity) || HasMotion(part.AssemblyAngularVelocity)))),
                "MemoryTrackingEnabled" => DynValue.False,
                "PhysicsStepTime" => DynValue.NewNumber(simulationPaused?0:localObservedPhysicsStepCost),
                "PhysicsStepTimeMs" => DynValue.NewNumber(simulationPaused?0:localObservedPhysicsStepCost*1000),
                _ => DynValue.Nil
            };
        }));
        meta.Set("__newindex", DynValue.NewCallback((_, _) =>
            throw new ScriptRuntimeException("Stats properties are read-only.")));
        meta.ReadOnly = true;
        service.MetaTable = meta;
        service.ReadOnly = true;
        return service;
    }

    private static bool HasMotion(float[] velocity) =>
        velocity.Any(component => float.IsFinite(component) && component != 0);

    private int CountLocalStatsVirtualRoots(Table game)
    {
        var roots = new HashSet<Table>(ReferenceEqualityComparer.Instance);
        var scene = new HashSet<Table>(instances.Values, ReferenceEqualityComparer.Instance);
        foreach (var pair in game.Pairs)
            if (pair.Value.Type == DataType.Table && !scene.Contains(pair.Value.Table))
                roots.Add(pair.Value.Table);
        return roots.Count;
    }
}

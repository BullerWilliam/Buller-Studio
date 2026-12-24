using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private const double LegacySchedulerMinimum = .029;

    private void InstallLegacyRobloxScheduler()
    {
        var waitFactory = script.DoString("""
            local yield, type, max, min, huge, error = coroutine.yield, type, math.max, math.min, math.huge, error
            return function(gameTime, hostElapsed)
                return function(duration)
                    if type(duration) == 'number' and (duration ~= duration or duration == huge or duration == -huge) then error('wait expects a finite duration') end
                    local target = type(duration) == 'number' and max(0.029, duration) or 0.03
                    target = min(target, 86400)
                    local start = gameTime()
                    repeat yield() until gameTime() - start >= target
                    return gameTime() - start, hostElapsed()
                end
            end
            """);
        script.Globals.Set("wait", script.Call(waitFactory, script.Globals.Get("time"), script.Globals.Get("elapsedTime")));
        script.Globals.Set("spawn", DynValue.NewCallback((_, args) =>
        {
            if (args.Count == 0) throw new ScriptRuntimeException("spawn expects a callback function.");
            return ScheduleLegacyRobloxCallback(args[0], LegacySchedulerMinimum, "spawn");
        }, "spawn"));
        script.Globals.Set("delay", DynValue.NewCallback((_, args) =>
        {
            if (args.Count < 2) throw new ScriptRuntimeException("delay expects a duration and callback function.");
            double duration = args[0].IsNil() ? LegacySchedulerMinimum : args[0].Type == DataType.Number ? args[0].Number : double.NaN;
            if (!double.IsFinite(duration)) throw new ScriptRuntimeException("delay expects a finite duration.");
            return ScheduleLegacyRobloxCallback(args[1], Math.Clamp(duration, LegacySchedulerMinimum, 86400), "delay");
        }, "delay"));
    }

    private DynValue ScheduleLegacyRobloxCallback(DynValue callback, double duration, string method)
    {
        if (callback.Type is not (DataType.Function or DataType.ClrFunction)) throw new ScriptRuntimeException($"{method} expects a callback function.");
        if (currentGameScript is not { } owner || !IsTaskOwnerActive(owner)) throw new ScriptRuntimeException($"{method} requires a live script context.");
        var handle = script.CreateCoroutine(callback);
        scheduledTasks.Add(new ScheduledTask(owner, handle, [], 0, false)
        {
            LegacyScheduledAt = simulationTime,
            LegacyDueAt = simulationTime + duration,
            SuppressScriptContextError = localScriptContextSuppressed
        });
        return DynValue.Void;
    }
}

using System.Diagnostics;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private static readonly (long Timestamp, double Seconds) localHostClock = InitializeLocalHostClock();

    private static (long Timestamp, double Seconds) InitializeLocalHostClock()
    {
        double elapsed = 0;
        try
        {
            using var process = Process.GetCurrentProcess();
            elapsed = Math.Max(0, (DateTime.UtcNow - process.StartTime.ToUniversalTime()).TotalSeconds);
        }
        catch (Exception exception) when (exception is InvalidOperationException or System.ComponentModel.Win32Exception or NotSupportedException) { }
        return (Stopwatch.GetTimestamp(), elapsed);
    }

    private static double ReadLocalHostElapsed() => localHostClock.Seconds + Stopwatch.GetElapsedTime(localHostClock.Timestamp).TotalSeconds;

    private void InstallRobloxGlobalClocks()
    {
        script.Globals.Set("time", DynValue.NewCallback((_, _) => DynValue.NewNumber(simulationTime), "time"));
        script.Globals.Set("tick", DynValue.NewCallback((_, _) => DynValue.NewNumber((DateTimeOffset.UtcNow - DateTimeOffset.UnixEpoch).TotalSeconds), "tick"));
        script.Globals.Set("elapsedTime", DynValue.NewCallback((_, _) => DynValue.NewNumber(ReadLocalHostElapsed()), "elapsedTime"));
    }
}

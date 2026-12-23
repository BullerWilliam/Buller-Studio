using System.Diagnostics;
using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private readonly long localServerClockStart = Stopwatch.GetTimestamp();
    private readonly double localServerUnixStart = (DateTimeOffset.UtcNow - DateTimeOffset.UnixEpoch).TotalSeconds;

    private void InstallLocalServerClock(SceneNode node, Table instance)
    {
        instance.Set("GetServerTimeNow", DynValue.NewCallback((_, args) =>
        {
            if (!IsLiveInstance(node, instance) || args.Count != SearchArgumentIndex(instance, args))
                throw new ScriptRuntimeException("GetServerTimeNow expects no arguments on a live Workspace.");
            return DynValue.NewNumber(localServerUnixStart + Stopwatch.GetElapsedTime(localServerClockStart).TotalSeconds);
        }));
    }
}

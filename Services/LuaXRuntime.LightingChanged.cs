using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private sealed record LightingSkySnapshot(string Id, string Front, string Back, string Left, string Right, string Top, string Bottom);
    private sealed record LightingAtmosphereSnapshot(string Id, string Color, string Decay, float Density, float Haze, float Glare, float Offset);
    private sealed record LightingSnapshot(float Brightness, string Ambient, float ClockTime,
        LightingSkySnapshot[] Skies, LightingAtmosphereSnapshot[] Atmospheres);
    private LightingSnapshot? previousLightingSnapshot;

    private LightingSnapshot CaptureLightingSnapshot()
    {
        var lighting = project.Lighting;
        return new LightingSnapshot(lighting.Brightness, lighting.Ambient, lighting.ClockTime,
            lighting.Children.Where(child => child.Type == "Sky").OrderBy(child => child.Id, StringComparer.Ordinal)
                .Select(child => new LightingSkySnapshot(child.Id, child.SkyboxFront, child.SkyboxBack, child.SkyboxLeft,
                    child.SkyboxRight, child.SkyboxTop, child.SkyboxBottom)).ToArray(),
            lighting.Children.Where(child => child.Type == "Atmosphere")
                .Select(child => new LightingAtmosphereSnapshot(child.Id, child.Color, child.AtmosphereDecay, child.Density,
                    child.Haze, child.Glare, child.Offset)).ToArray());
    }

    private void CheckLightingChanged()
    {
        var current = CaptureLightingSnapshot();
        var previous = previousLightingSnapshot;
        previousLightingSnapshot = current;
        if (previous is null) return;
        var skyChanged = !previous.Skies.SequenceEqual(current.Skies);
        var lightChanged = previous.Brightness != current.Brightness || previous.Ambient != current.Ambient
            || previous.ClockTime != current.ClockTime
            || current.Atmospheres.Any(next => previous.Atmospheres.Any(old => old.Id == next.Id && old != next));
        if (!bindableEventCallbacks.TryGetValue(RemoteSignalKey(project.Lighting.Id, "LightingChanged"), out var listeners)) return;
        if (skyChanged) QueueLightingChanged(listeners, true);
        if (lightChanged) QueueLightingChanged(listeners, false);
    }

    private void QueueLightingChanged(List<BindableConnection> listeners, bool skyChanged)
    {
        foreach (var connection in listeners.ToArray())
        {
            if (!connection.Connected || !IsTaskOwnerActive(connection.Owner)) continue;
            scheduledTasks.Add(new ScheduledTask(connection.Owner, script.CreateCoroutine(connection.Function),
                [DynValue.NewBoolean(skyChanged)], 0, true));
        }
    }
}

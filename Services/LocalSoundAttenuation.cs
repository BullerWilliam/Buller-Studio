using System.Numerics;
using BullerStudio.Models;

namespace BullerStudio.Services;

public static class LocalSoundAttenuation
{
    public static double CalculateVolumeAtPosition(SceneNode sound, Vector3? sourcePosition, float[]? listenerPosition, float soundGroupVolume, float masterVolume)
    {
        var soundVolume = float.IsFinite(sound.Volume) ? Math.Clamp(sound.Volume, 0, 1) : 0;
        var groupVolume = float.IsFinite(soundGroupVolume) ? Math.Clamp(soundGroupVolume, 0, 1) : 1;
        var master = float.IsFinite(masterVolume) ? Math.Clamp(masterVolume, 0, 1) : 1;
        var volume = soundVolume * groupVolume * master;
        if (sourcePosition is null) return volume;
        if (listenerPosition is null || listenerPosition.Length < 3 || !listenerPosition.Take(3).All(float.IsFinite)) return 0;
        var dx = sourcePosition.Value.X - listenerPosition[0];
        var dy = sourcePosition.Value.Y - listenerPosition[1];
        var dz = sourcePosition.Value.Z - listenerPosition[2];
        var distance = MathF.Sqrt(dx * dx + dy * dy + dz * dz);
        if (!float.IsFinite(distance)) return 0;
        var minimum = float.IsFinite(sound.RollOffMinDistance) ? Math.Clamp(sound.RollOffMinDistance, 0, 1000) : 10;
        var maximum = float.IsFinite(sound.RollOffMaxDistance) ? Math.Clamp(sound.RollOffMaxDistance, minimum + .01f, 10000) : 100;
        if (distance <= minimum) return volume;
        if (distance >= maximum) return 0;
        var linear = Math.Clamp(1 - (distance - minimum) / (maximum - minimum), 0, 1);
        var inverse = minimum <= 0 ? 0 : Math.Clamp(minimum / distance, 0, 1);
        var attenuation = sound.RollOffMode switch
        {
            "Linear" => linear,
            "LinearSquare" => linear * linear,
            "Inverse" => inverse,
            "InverseTapered" => Math.Min(inverse, linear * linear),
            _ => Math.Min(inverse, linear * linear)
        };
        return volume * attenuation;
    }

}

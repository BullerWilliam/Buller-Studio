using System.Globalization;
using BullerStudio.Models;

namespace BullerStudio.Services;

internal static class PairedPropertyEditor
{
    internal static string? Format(SceneNode node, string property) => Read(node, property) is { } pair
        ? string.Join(", ", pair.Select(value => value.ToString("G9", CultureInfo.InvariantCulture))) : null;

    private static float[]? Read(SceneNode node, string property) => (node.Type, property) switch
    {
        ("ParticleEmitter", "Speed") => node.SpeedRange,
        ("ParticleEmitter", "Lifetime") => node.LifetimeRange,
        ("ParticleEmitter", "SpreadAngle") => node.SpreadAngle,
        ("LinearVelocity", "PlaneVelocity") => node.PlaneVelocity,
        ("LinearVelocity", "MaxPlanarAxesForce") => node.MaxPlanarAxesForce,
        ("UISizeConstraint", "MinSize") => node.MinSize,
        ("UISizeConstraint", "MaxSize") => node.MaxSize,
        _ => null
    };

    internal static bool TryApply(SceneNode node, string property, string input, out bool changed, out bool linkedChanged)
    {
        changed = linkedChanged = false;
        if (Read(node, property) is not { } current) return false;
        var tokens = input.Split([',', ' '], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (tokens.Length != 2) return false;
        var values = new float[2];
        for (var index = 0; index < values.Length; index++)
            if (!float.TryParse(tokens[index], NumberStyles.Float, CultureInfo.InvariantCulture, out values[index]) ||
                !float.IsFinite(values[index])) return false;
        var (min, max) = (node.Type, property) switch
        {
            ("ParticleEmitter", "Speed") => (-100f, 100f),
            ("ParticleEmitter", "Lifetime") => (.05f, 30f),
            ("ParticleEmitter", "SpreadAngle") => (0f, 360f),
            ("LinearVelocity", "PlaneVelocity") => (-10000f, 10000f),
            _ => (0f, 1000000f)
        };
        for (var index = 0; index < values.Length; index++)
            values[index] = Math.Clamp(values[index], min, max);
        if (node.Type == "ParticleEmitter" && property is "Speed" or "Lifetime")
            values[1] = Math.Max(values[0], values[1]);
        if (node.Type == "UISizeConstraint" && property == "MaxSize")
            for (var index = 0; index < values.Length; index++)
                values[index] = Math.Clamp(values[index], node.MinSize[index], max);
        changed = !values.SequenceEqual(current);
        if (node.Type == "UISizeConstraint" && property == "MinSize")
        {
            float[] newMax = [Math.Max(values[0], node.MaxSize[0]), Math.Max(values[1], node.MaxSize[1])];
            linkedChanged = !node.MaxSize.SequenceEqual(newMax);
            if (linkedChanged) node.MaxSize = newMax;
        }
        if (changed)
        {
            switch (node.Type, property)
            {
                case ("ParticleEmitter", "Speed"): node.SpeedRange = values; break;
                case ("ParticleEmitter", "Lifetime"): node.LifetimeRange = values; break;
                case ("ParticleEmitter", "SpreadAngle"): node.SpreadAngle = values; break;
                case ("LinearVelocity", "PlaneVelocity"): node.PlaneVelocity = values; break;
                case ("LinearVelocity", "MaxPlanarAxesForce"): node.MaxPlanarAxesForce = values; break;
                case ("UISizeConstraint", "MinSize"): node.MinSize = values; break;
                case ("UISizeConstraint", "MaxSize"): node.MaxSize = values; break;
            }
        }
        changed |= linkedChanged;
        return true;
    }
}

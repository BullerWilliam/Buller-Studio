using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private readonly Dictionary<string, ParticleEmitter2DSimulation> particleEmitter2DSimulations = new(StringComparer.Ordinal);

    private static bool IsParticleEmitter2DProperty(SceneNode n, string name) => n.Type == "ParticleEmitter2D" && name is
        "Enabled" or "Rate" or "TimeScale" or "Lifetime" or "Speed" or "Acceleration" or "EmissionAngle" or
        "EmissionOffset" or "EmissionSpread" or "SpreadAngle" or "Size" or "Transparency";

    private ParticleEmitter2DSettings ParticleEmitter2DSettingsFor(SceneNode n)
    {
        var size = n.SizeSequence.Count >= 2 ? n.SizeSequence.Select(x => new ParticleEmitter2DKeypoint(x.Time, x.Value, x.Envelope)).ToArray() : [new(0, 4), new(1, 4)];
        var transparency = n.TransparencySequence.Count >= 2 ? n.TransparencySequence.Select(x => new ParticleEmitter2DKeypoint(x.Time, x.Value, x.Envelope)).ToArray() : [new(0, 0), new(1, 0)];
        var speed = n.SpeedRange is { Length: >= 2 } ? (n.SpeedRange[0], n.SpeedRange[1]) : (0f, 0f);
        var lifetime = n.LifetimeRange is { Length: >= 2 } ? (n.LifetimeRange[0], n.LifetimeRange[1]) : (1f, 1f);
        var spreadAngle = n.SpreadAngle is { Length: >= 2 } ? n.SpreadAngle[1] : 0;
        return new ParticleEmitter2DSettings
        {
            Enabled = n.Enabled, Rate = n.Rate, TimeScale = n.TimeScale, Lifetime = lifetime, Speed = speed,
            Acceleration = (n.ParticleAcceleration2D[0], n.ParticleAcceleration2D[1]),
            Offset = (n.ParticleEmissionOffset2D[0], n.ParticleEmissionOffset2D[1]),
            Spread = (n.ParticleEmissionSpread2D[0], n.ParticleEmissionSpread2D[1]), Angle = n.Angle,
            SpreadAngle = spreadAngle, Size = size, Transparency = transparency
        };
    }

    private ParticleEmitter2DSimulation GetParticleEmitter2DSimulation(SceneNode n)
        => particleEmitter2DSimulations.TryGetValue(n.Id, out var value) ? value : particleEmitter2DSimulations.Count >= 128 ? throw new ScriptRuntimeException("ParticleEmitter2D active emitter limit reached.") : particleEmitter2DSimulations[n.Id] = new(StableParticleSeed(n.Id), 128);

    private static int StableParticleSeed(string id)
    {
        unchecked { var hash = 17; foreach (var ch in id) hash = hash * 31 + ch; return hash; }
    }

    private DynValue GetParticleEmitter2DProperty(SceneNode n, string property)
    {
        var settings = ParticleEmitter2DSettingsFor(n);
        return property switch
        {
            "Enabled" => DynValue.NewBoolean(settings.Enabled), "Rate" => DynValue.NewNumber(settings.Rate),
            "TimeScale" => DynValue.NewNumber(settings.TimeScale), "Lifetime" => NumberRangeValue(n.LifetimeRange),
            "Speed" => NumberRangeValue(n.SpeedRange), "Acceleration" => Vector2Value([(float)settings.Acceleration.X, (float)settings.Acceleration.Y]),
            "EmissionAngle" => DynValue.NewNumber(settings.Angle), "EmissionOffset" => Vector2Value([(float)settings.Offset.X, (float)settings.Offset.Y]),
            "EmissionSpread" => Vector2Value([(float)settings.Spread.X, (float)settings.Spread.Y]), "SpreadAngle" => DynValue.NewNumber(settings.SpreadAngle),
            "Size" => NumberSequenceValue(n.SizeSequence.Count >= 2 ? n.SizeSequence : [new(0, 4), new(1, 4)]),
            "Transparency" => NumberSequenceValue(n.TransparencySequence.Count >= 2 ? n.TransparencySequence : [new(0, 0), new(1, 0)]),
            _ => DynValue.Nil
        };
    }

    private ParticleEmitter2DSettings ParticleEmitter2DWith(SceneNode n, string property, DynValue value)
    {
        var current = ParticleEmitter2DSettingsFor(n);
        switch (property)
        {
            case "Enabled" when value.Type == DataType.Boolean: return current with { Enabled = value.Boolean };
            case "Rate" when value.Type == DataType.Number && double.IsFinite(value.Number): return current with { Rate = value.Number };
            case "TimeScale" when value.Type == DataType.Number && double.IsFinite(value.Number): return current with { TimeScale = value.Number };
            case "Lifetime" when TryReadNumberRange(value, out var lifetime): return current with { Lifetime = (lifetime[0], lifetime[1]) };
            case "Speed" when TryReadNumberRange(value, out var speed): return current with { Speed = (speed[0], speed[1]) };
            case "Acceleration" when TryReadVector2(value, out var acceleration): return current with { Acceleration = (acceleration[0], acceleration[1]) };
            case "EmissionAngle" when value.Type == DataType.Number && double.IsFinite(value.Number): return current with { Angle = value.Number };
            case "EmissionOffset" when TryReadVector2(value, out var offset): return current with { Offset = (offset[0], offset[1]) };
            case "EmissionSpread" when TryReadVector2(value, out var spread): return current with { Spread = (spread[0], spread[1]) };
            case "SpreadAngle" when value.Type == DataType.Number && double.IsFinite(value.Number): return current with { SpreadAngle = value.Number };
            case "Size" when TryReadNumberSequence(value, out var size): return current with { Size = size.Select(x => new ParticleEmitter2DKeypoint(x.Time, x.Value, x.Envelope)).ToArray() };
            case "Transparency" when TryReadNumberSequence(value, out var transparency): return current with { Transparency = transparency.Select(x => new ParticleEmitter2DKeypoint(x.Time, x.Value, x.Envelope)).ToArray() };
            default: throw new ScriptRuntimeException("Invalid ParticleEmitter2D property value.");
        }
    }

    private DynValue SetParticleEmitter2DProperty(SceneNode n, string property, DynValue value)
    {
        if (!instances.TryGetValue(n.Id,out var live) || !IsLiveInstance(n,live)) throw new ScriptRuntimeException("ParticleEmitter2D is not live.");
        var candidate = ParticleEmitter2DWith(n, property, value);
        if (ParticleEmitter2DSettingsEqual(ParticleEmitter2DSettingsFor(n), candidate)) return DynValue.Nil;
        try { ParticleEmitter2DSimulation.ValidateSettings(candidate); }
        catch (ArgumentException) { throw new ScriptRuntimeException("ParticleEmitter2D property is outside the supported finite range."); }
        switch (property)
        {
            case "Enabled": n.Enabled = candidate.Enabled; break;
            case "Rate": n.Rate = (float)candidate.Rate; break;
            case "TimeScale": n.TimeScale = (float)candidate.TimeScale; break;
            case "Lifetime": n.LifetimeRange = [(float)candidate.Lifetime.Min, (float)candidate.Lifetime.Max]; break;
            case "Speed": n.SpeedRange = [(float)candidate.Speed.Min, (float)candidate.Speed.Max]; break;
            case "Acceleration": n.ParticleAcceleration2D = [(float)candidate.Acceleration.X, (float)candidate.Acceleration.Y]; break;
            case "EmissionAngle": n.Angle = (float)candidate.Angle; break;
            case "EmissionOffset": n.ParticleEmissionOffset2D = [(float)candidate.Offset.X, (float)candidate.Offset.Y]; break;
            case "EmissionSpread": n.ParticleEmissionSpread2D = [(float)candidate.Spread.X, (float)candidate.Spread.Y]; break;
            case "SpreadAngle": n.SpreadAngle = [0, (float)candidate.SpreadAngle]; break;
            case "Size": n.SizeSequence = candidate.Size.Select(x => new ParticleNumberKeypoint((float)x.Time, (float)x.Value, (float)x.Envelope)).ToList(); break;
            case "Transparency": n.TransparencySequence = candidate.Transparency.Select(x => new ParticleNumberKeypoint((float)x.Time, (float)x.Value, (float)x.Envelope)).ToList(); break;
        }
        NotifyPropertyChanged(n, property, GetParticleEmitter2DProperty(n, property));
        return DynValue.Nil;
    }

    private static bool ParticleEmitter2DSettingsEqual(ParticleEmitter2DSettings a, ParticleEmitter2DSettings b)
        => a.Enabled == b.Enabled && a.Rate == b.Rate && a.TimeScale == b.TimeScale && a.Lifetime == b.Lifetime && a.Speed == b.Speed && a.Acceleration == b.Acceleration && a.Offset == b.Offset && a.Spread == b.Spread && a.Angle == b.Angle && a.SpreadAngle == b.SpreadAngle && a.Size.SequenceEqual(b.Size) && a.Transparency.SequenceEqual(b.Transparency);

    private void InstallParticleEmitter2D(SceneNode n, Table instance)
    {
        instance.Set("Clear", DynValue.NewCallback((_, args) =>
        {
            RequireParticleMethodArgs(n, instance, args, 0, "Clear"); if (!HasGuiParent(n) || !IsAttached(n)) return DynValue.Nil; GetParticleEmitter2DSimulation(n).Clear(); return DynValue.Nil;
        }));
        instance.Set("Emit", DynValue.NewCallback((_, args) =>
        {
            var index = RequireParticleMethodArgs(n, instance, args, 0, "Emit", 1);
            var count = args.Count == index ? 16 : ReadParticleCount(args[index]);
            if (!HasGuiParent(n) || !IsAttached(n)) return DynValue.Nil;
            GetParticleEmitter2DSimulation(n).Emit(count, ParticleEmitter2DSettingsFor(n)); return DynValue.Nil;
        }));
        instance.Set("FastForward", DynValue.NewCallback((_, args) =>
        {
            var index = RequireParticleMethodArgs(n, instance, args, 1, "FastForward");
            if (!HasGuiParent(n) || !IsAttached(n)) return DynValue.Nil;
            var frames = ReadParticleCount(args[index]);
            if (frames > 600) throw new ScriptRuntimeException("FastForward is limited to 600 frames per call.");
            var settings = ParticleEmitter2DSettingsFor(n);
            for (var i = 0; i < frames; i++) GetParticleEmitter2DSimulation(n).Step(1.0 / 60, settings);
            return DynValue.Nil;
        }));
    }

    private int RequireParticleMethodArgs(SceneNode node, Table instance, CallbackArguments args, int minimum, string name, int? maximum = null)
    {
        var index = SearchArgumentIndex(instance, args);
        if (!IsLiveInstance(node, instance)) throw new ScriptRuntimeException($"{name} receiver is no longer live.");
        var count = args.Count - index;
        if (count < minimum || count > (maximum ?? minimum)) throw new ScriptRuntimeException($"{name} has invalid argument count.");
        return index;
    }

    private static int ReadParticleCount(DynValue value)
    {
        if (value.Type != DataType.Number || !double.IsFinite(value.Number) || value.Number < 0 || value.Number > 10000 || value.Number != Math.Truncate(value.Number))
            throw new ScriptRuntimeException("Particle count must be an integral number from 0 to 10000.");
        return (int)value.Number;
    }

    private void AdvanceParticleEmitter2D(double elapsed)
    {
        var candidates = KnownNodes().Where(n => n.Type == "ParticleEmitter2D" && instances.ContainsKey(n.Id) && IsAttached(n) && HasGuiParent(n)).OrderByDescending(n => particleEmitter2DSimulations.ContainsKey(n.Id)).Take(128).ToArray();
        foreach (var node in candidates)
        {
            if (!IsAttached(node) || !HasGuiParent(node))
            {
                if (particleEmitter2DSimulations.Remove(node.Id, out var detached)) detached.Clear();
                continue;
            }
            if (!particleEmitter2DSimulations.TryGetValue(node.Id, out var simulation))
            {
                if (!node.Enabled || node.Rate <= 0 || particleEmitter2DSimulations.Count >= 128) continue;
                simulation = particleEmitter2DSimulations[node.Id] = new(StableParticleSeed(node.Id), 128);
            }
            simulation.Step(Math.Min(elapsed, .25), ParticleEmitter2DSettingsFor(node));
        }
        foreach (var (id, simulation) in particleEmitter2DSimulations.ToArray())
        {
            if (FindNode(id) is not { Type: "ParticleEmitter2D" } existing || !IsAttached(existing) || !HasGuiParent(existing))
            { simulation.Clear(); particleEmitter2DSimulations.Remove(id); }
        }
    }

    private bool HasGuiParent(SceneNode node)
    {
        var parent = FindParentNode(node);
        return parent is not null && parent.Type is "Frame" or "ScrollingFrame" or "ViewportFrame" or "VideoFrame" or "ImageLabel" or "ImageButton" or "TextLabel" or "TextButton" or "TextBox" or "CanvasGroup" or "UICanvasGroup";
    }

    public IReadOnlyList<ParticleEmitter2DSnapshot> SnapshotParticleEmitter2DForTests(string id)
        => particleEmitter2DSimulations.TryGetValue(id, out var simulation) ? simulation.Snapshot() : [];

}

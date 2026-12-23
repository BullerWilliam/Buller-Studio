using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private static readonly string[] HapticEffectProperties = ["Type", "Looped", "Position", "Radius"];

    private void InstallHapticEffectEnum(Table enums)
    {
        var table = new Table(script);
        foreach (var type in HapticEffectData.Types) table.Set(type, DynValue.NewString(type));
        enums.Set("HapticEffectType", DynValue.NewTable(table));
    }

    private static string? HapticEffectProperty(SceneNode node, string name) =>
        node.Type == "HapticEffect" ? HapticEffectProperties.FirstOrDefault(property => property.Equals(name, StringComparison.OrdinalIgnoreCase)) : null;

    private DynValue GetHapticEffectProperty(SceneNode node, string name)
    {
        var effect = node.HapticEffect ?? new HapticEffectData();
        return name switch
        {
            "Type" => DynValue.NewString(effect.Type),
            "Looped" => DynValue.NewBoolean(effect.Looped),
            "Radius" => DynValue.NewNumber(effect.Radius),
            "Position" => VectorValue(effect.Position),
            _ => DynValue.Nil
        };
    }

    private DynValue SetHapticEffectProperty(SceneNode node, string name, DynValue value)
    {
        if (!instances.ContainsKey(node.Id)) return DynValue.Nil;
        var before = GetHapticEffectProperty(node, name);
        if (before.Type != value.Type) throw new ScriptRuntimeException("HapticEffect property has the wrong type.");
        var effect = node.HapticEffect ?? new HapticEffectData();
        switch (name)
        {
            case "Type":
                if (!HapticEffectData.Types.Contains(value.String)) throw new ScriptRuntimeException("Invalid haptic effect type.");
                if (effect.Type == value.String) return DynValue.Nil;
                effect.Type = value.String;
                break;
            case "Looped":
                if (effect.Looped == value.Boolean) return DynValue.Nil;
                effect.Looped = value.Boolean;
                break;
            case "Radius":
                if (!HapticEffectData.ValidRadius(value.Number)) throw new ScriptRuntimeException("Radius must be a nonnegative finite number.");
                var radius = (float)value.Number;
                if (effect.Radius == radius) return DynValue.Nil;
                effect.Radius = radius;
                break;
            case "Position":
                if (!TryReadVector3(value, out var position)) throw new ScriptRuntimeException("Position must be a Vector3.");
                var next = VectorArray(position);
                if (effect.Position.SequenceEqual(next)) return DynValue.Nil;
                effect.Position = next;
                break;
        }
        node.HapticEffect = effect;
        NotifyPropertyChanged(node, name, GetHapticEffectProperty(node, name));
        return DynValue.Nil;
    }

    private void InstallHapticEffect(SceneNode node, Table instance)
    {
        instance.Set("GetWaveformKeys", DynValue.NewCallback((_, args) =>
        {
            var index = SearchArgumentIndex(instance, args);
            if (!IsLiveInstance(node, instance)) return DynValue.Nil;
            var effect = node.HapticEffect ?? new HapticEffectData();
            if (args.Count != index) throw new ScriptRuntimeException("GetWaveformKeys expects no arguments.");
            if (effect.Type != "Custom") throw new ScriptRuntimeException("HapticEffect.Type is not Custom.");
            var result = new Table(script);
            for (var i = 0; i < effect.Keys.Count; i++) result.Set(i + 1, MakeFloatCurveKey(effect.Keys[i]));
            return DynValue.NewTable(result);
        }));
        instance.Set("SetWaveformKeys", DynValue.NewCallback((_, args) =>
        {
            var index = SearchArgumentIndex(instance, args);
            if (!IsLiveInstance(node, instance)) return DynValue.Nil;
            var effect = node.HapticEffect ?? new HapticEffectData();
            if (effect.Type != "Custom") throw new ScriptRuntimeException("HapticEffect.Type is not Custom.");
            if (args.Count != index + 1 || args[index].Type != DataType.Table) throw new ScriptRuntimeException("SetWaveformKeys expects an array of FloatCurveKeys.");
            var array = args[index].Table;
            var count = array.Length;
            if (count > FloatCurveEvaluator.MaximumKeys || array.Pairs.Any(pair => pair.Key.Type != DataType.Number || pair.Key.Number < 1 ||
                    pair.Key.Number > count || Math.Truncate(pair.Key.Number) != pair.Key.Number))
                throw new ScriptRuntimeException("SetWaveformKeys expects a bounded dense array.");
            var keys = new List<FloatCurveKeyData>(count);
            var times = new HashSet<float>();
            for (var i = 1; i <= count; i++)
            {
                if (!TryCurveKey(array.Get(i), out var key) || !FloatCurveEvaluator.IsValid(key) || key.Time < 0 || key.Value is < 0 or > 1 || !times.Add(key.Time))
                    throw new ScriptRuntimeException("Waveform keys need unique nonnegative times and intensity from 0 to 1.");
                keys.Add(key);
            }
            effect.Keys = FloatCurveEvaluator.Normalize(keys);
            node.HapticEffect = effect;
            return DynValue.Nil;
        }));
    }
}

using System.Buffers.Binary;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private const long RandomSafeInteger = 9007199254740991L;
    private readonly ConditionalWeakTable<Table, RobloxRandomState> randomObjects = new();
    private Table randomObjectMetatable = null!;

    private sealed class RobloxRandomState(ulong seed)
    {
        public ulong State { get; private set; } = seed;

        // Local deterministic SplitMix64, based on Sebastiano Vigna's public-domain reference
        // https://prng.di.unimi.it/splitmix.c; not a claim of Roblox's proprietary seed sequence.
        public ulong Next()
        {
            unchecked
            {
                State += 0x9E3779B97F4A7C15UL;
                ulong value = State;
                value = (value ^ (value >> 30)) * 0xBF58476D1CE4E5B9UL;
                value = (value ^ (value >> 27)) * 0x94D049BB133111EBUL;
                return value ^ (value >> 31);
            }
        }

        public ulong Bounded(ulong width)
        {
            ulong threshold = unchecked(0UL - width) % width;
            ulong sample;
            do sample = Next(); while (sample < threshold);
            return sample % width;
        }

        public double UnitInclusive() => (double)(Next() >> 11) / RandomSafeInteger;
    }

    private DynValue RobloxRandomValue(ulong seed)
    {
        var handle = new Table(script);
        randomObjects.Add(handle, new RobloxRandomState(seed));
        runtimeTypeTags.Add(handle, new LuaXTypeTag("Random"));
        handle.MetaTable = randomObjectMetatable;
        handle.ReadOnly = true;
        return DynValue.NewTable(handle);
    }

    private RobloxRandomState RobloxRandomReceiver(CallbackArguments args)
    {
        if (args.Count > 0 && args[0].Type == DataType.Table && randomObjects.TryGetValue(args[0].Table, out var state)) return state;
        throw new ScriptRuntimeException("Random method expects a Random receiver.");
    }

    private static double RobloxRandomNumber(DynValue value)
    {
        if (value.Type != DataType.Number || !double.IsFinite(value.Number))
            throw new ScriptRuntimeException("Random expects a finite numeric bound.");
        return value.Number;
    }

    private static long RobloxRandomInteger(DynValue value)
    {
        var number = Math.Truncate(RobloxRandomNumber(value));
        if (number < -RandomSafeInteger || number > RandomSafeInteger)
            throw new ScriptRuntimeException("Random integer bounds exceed the local exact integer range.");
        return (long)number;
    }

    private void InstallRobloxRandom()
    {
        var methods = new Table(script);
        methods.Set("NextInteger", DynValue.NewCallback((_, args) =>
        {
            if (args.Count != 3) throw new ScriptRuntimeException("Random:NextInteger expects two bounds.");
            var state = RobloxRandomReceiver(args);
            long lower = RobloxRandomInteger(args[1]);
            long upper = RobloxRandomInteger(args[2]);
            if (lower > upper) (lower, upper) = (upper, lower);
            ulong width = (ulong)(upper - lower) + 1;
            return DynValue.NewNumber(lower + (long)state.Bounded(width));
        }));
        methods.Set("NextNumber", DynValue.NewCallback((_, args) =>
        {
            if (args.Count is not (1 or 3)) throw new ScriptRuntimeException("Random:NextNumber expects zero or two bounds.");
            var state = RobloxRandomReceiver(args);
            double lower = args.Count == 1 ? 0 : RobloxRandomNumber(args[1]);
            double upper = args.Count == 1 ? 1 : RobloxRandomNumber(args[2]);
            if (lower > upper) throw new ScriptRuntimeException("Random:NextNumber bounds are reversed.");
            double t = state.UnitInclusive();
            if (t == 0 || lower == upper) return DynValue.NewNumber(lower);
            if (t == 1) return DynValue.NewNumber(upper);
            double value = lower < 0 && upper > 0 ? lower * (1 - t) + upper * t : lower + (upper - lower) * t;
            return DynValue.NewNumber(Math.Clamp(value, lower, upper));
        }));
        methods.Set("Shuffle", DynValue.NewCallback((_, args) =>
        {
            if (args.Count != 2) throw new ScriptRuntimeException("Random:Shuffle expects a table.");
            var state = RobloxRandomReceiver(args);
            var table = RequireLuauTable(args[1], "Shuffle");
            if (table.ReadOnly) throw new ScriptRuntimeException("Random:Shuffle cannot modify a frozen table.");
            int length = table.Length;
            if (length > 1_000_000) throw new ScriptRuntimeException("Random:Shuffle exceeds the local array limit.");
            for (int i = 1; i <= length; i++)
                if (table.RawGet(i).IsNil()) throw new ScriptRuntimeException("Random:Shuffle cannot shuffle an array with holes.");

            for (int i = length; i > 1; i--)
            {
                int j = 1 + (int)state.Bounded((ulong)i);
                if (j == i) continue;
                var first = table.RawGet(i);
                var chosen = table.RawGet(j);
                table.Set(i, chosen);
                table.Set(j, first);
            }
            return DynValue.Void;
        }));
        methods.Set("NextUnitVector", DynValue.NewCallback((_, args) =>
        {
            if (args.Count != 1) throw new ScriptRuntimeException("Random:NextUnitVector expects no arguments.");
            var state = RobloxRandomReceiver(args);
            double z = 2 * state.UnitInclusive() - 1;
            double azimuth = Math.Tau * state.UnitInclusive();
            double radius = Math.Sqrt(Math.Max(0, 1 - z * z));
            return VectorValue([(float)(radius * Math.Cos(azimuth)), (float)(radius * Math.Sin(azimuth)), (float)z]);
        }));
        methods.Set("Clone", DynValue.NewCallback((_, args) =>
        {
            if (args.Count != 1) throw new ScriptRuntimeException("Random:Clone expects no arguments.");
            return RobloxRandomValue(RobloxRandomReceiver(args).State);
        }));
        methods.ReadOnly = true;
        randomObjectMetatable = new Table(script);
        randomObjectMetatable.Set("__index", DynValue.NewTable(methods));
        randomObjectMetatable.Set("__metatable", DynValue.False);
        randomObjectMetatable.ReadOnly = true;

        var library = new Table(script);
        library.Set("new", DynValue.NewCallback((_, args) =>
        {
            if (args.Count > 1) throw new ScriptRuntimeException("Random.new expects an optional numeric seed.");
            if (args.Count == 0 || args[0].IsNil())
                return RobloxRandomValue(BinaryPrimitives.ReadUInt64LittleEndian(RandomNumberGenerator.GetBytes(sizeof(ulong))));
            if (args[0].Type != DataType.Number || double.IsNaN(args[0].Number))
                throw new ScriptRuntimeException("Random.new expects a numeric seed.");
            double seed = Math.Truncate(args[0].Number);
            if (seed < -RandomSafeInteger || seed > RandomSafeInteger) seed = 0;
            return RobloxRandomValue(unchecked((ulong)(long)seed));
        }));
        library.ReadOnly = true;
        script.Globals.Set("Random", DynValue.NewTable(library));
    }
}

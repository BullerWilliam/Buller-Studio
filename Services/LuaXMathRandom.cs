// Luau-compatible PCG32 seeded math.random behavior (MIT source adaptation; see third_party/luau-noise/NOTICE).
using System.Buffers.Binary;
using System.Numerics;
using System.Security.Cryptography;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private ulong localRandomState;

    private uint NextLocalRandom()
    {
        ulong previous = localRandomState;
        localRandomState = unchecked(previous * 6364136223846793005UL + 105UL);
        uint mixed = unchecked((uint)(((previous >> 18) ^ previous) >> 27));
        return BitOperations.RotateRight(mixed, (int)(previous >> 59));
    }

    private void SeedLocalRandom(ulong seed)
    {
        localRandomState = 0;
        NextLocalRandom();
        localRandomState = unchecked(localRandomState + seed);
        NextLocalRandom();
    }

    private static int LocalRandomInteger(CallbackArguments args, int index, string method)
    {
        var number = Math.Truncate(RequireLuauNumber(args, index, method));
        if (!double.IsFinite(number) || number < int.MinValue || number > int.MaxValue)
            throw new ScriptRuntimeException($"math.{method} expects a finite signed 32-bit integer at argument {index + 1}.");
        return (int)number;
    }

    private void InstallLuauRandom()
    {
        if (script.Globals.Get("math").Type != DataType.Table) return;
        var library = script.Globals.Get("math").Table;
        SeedLocalRandom(BinaryPrimitives.ReadUInt64LittleEndian(RandomNumberGenerator.GetBytes(sizeof(ulong))));
        library.Set("randomseed", DynValue.NewCallback((_, args) =>
        {
            SeedLocalRandom(unchecked((ulong)(long)LocalRandomInteger(args, 0, "randomseed")));
            return DynValue.Void;
        }));
        library.Set("random", DynValue.NewCallback((_, args) =>
        {
            if (args.Count == 0)
            {
                ulong low = NextLocalRandom();
                ulong high = NextLocalRandom();
                return DynValue.NewNumber(Math.ScaleB((double)((high << 32) | low), -64));
            }
            if (args.Count > 2) throw new ScriptRuntimeException("math.random expects zero, one, or two arguments.");
            long lower = args.Count == 1 ? 1 : LocalRandomInteger(args, 0, "random");
            long upper = LocalRandomInteger(args, args.Count - 1, "random");
            if (lower > upper) throw new ScriptRuntimeException("math.random interval is empty.");
            ulong width = (ulong)(upper - lower) + 1;
            if (width > uint.MaxValue) throw new ScriptRuntimeException("math.random interval is too large.");
            ulong scaled = width * NextLocalRandom();
            return DynValue.NewNumber(lower + (long)(scaled >> 32));
        }));
    }
}

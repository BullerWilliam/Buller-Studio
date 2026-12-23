using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private void InstallLuauStringByte()
    {
        if (script.Globals.Get("string").Type != DataType.Table) return;
        var library = script.Globals.Get("string").Table;
        var original = library.Get("byte");
        if (original.Type is not (DataType.Function or DataType.ClrFunction)) return;
        library.Set("byte", DynValue.NewCallback((context, args) =>
        {
            DynValue OriginalByte() => original.Type == DataType.ClrFunction
                ? original.Callback.ClrCallback(context, args)
                : context.Call(original, args.GetArray(0));
            if (args.Count == 0 || args[0].Type is not (DataType.String or DataType.Number) || args[0].CastToString() is not { } text)
                return OriginalByte();

            long Relative(long position) => position < 0 ? Math.Max(0, text.Length + position + 1) : position;
            long Index(int index, long fallback)
            {
                if (args.Count <= index || args[index].IsNil()) return fallback;
                var number = args[index].CastToNumber();
                if (number is null || !double.IsFinite(number.Value) || number.Value < int.MinValue || number.Value > int.MaxValue)
                    throw new ScriptRuntimeException("string.byte expects a finite signed 32-bit index.");
                return Relative((long)Math.Truncate(number.Value));
            }

            var initial = Index(1, 1);
            var first = Math.Max(1, initial);
            var last = Math.Min(text.Length, Index(2, initial));
            if (first > last) return DynValue.Void;

            for (long i = first; i <= last; i++)
                if (text[(int)i - 1] > 255) return OriginalByte();

            var count = last - first + 1;
            if (count > 1_000_000) throw new ScriptRuntimeException("string.byte result exceeds local tuple limit.");
            if (count == 1) return DynValue.NewNumber(text[(int)first - 1]);
            var values = new DynValue[(int)count];
            for (int i = 0; i < values.Length; i++)
                values[i] = DynValue.NewNumber(text[(int)first + i - 1]);
            return DynValue.NewTuple(values);
        }, "byte"));
    }
}

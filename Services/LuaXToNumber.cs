using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private static double? LuaXTryNumber(DynValue value)
    {
        if (value.Type == DataType.Number) return value.Number;
        if (value.Type != DataType.String || value.String.Contains('\0')) return null;
        if (value.CastToNumber() is { } number) return number;
        string text = value.String.Trim(' ', '\t', '\r', '\n', '\v', '\f');
        bool negative = text.StartsWith('-');
        if (negative || text.StartsWith('+')) text = text[1..];
        if (text.Equals("nan", StringComparison.OrdinalIgnoreCase)) return double.NaN;
        if (text.Equals("inf", StringComparison.OrdinalIgnoreCase) || text.Equals("infinity", StringComparison.OrdinalIgnoreCase))
            return negative ? double.NegativeInfinity : double.PositiveInfinity;
        return null;
    }

    private static bool LuaXIntegerSpace(char value) => value is ' ' or '\t' or '\r' or '\n' or '\v' or '\f';
    private static int LuaXIntegerDigit(char value) => value switch
    {
        >= '0' and <= '9' => value - '0',
        >= 'a' and <= 'z' => value - 'a' + 10,
        >= 'A' and <= 'Z' => value - 'A' + 10,
        _ => -1
    };

    private static double? LuaXUnsignedInteger(string text, int basis)
    {
        int position = 0;
        while (position < text.Length && LuaXIntegerSpace(text[position])) position++;
        bool negative = position < text.Length && text[position] == '-';
        if (position < text.Length && text[position] is '+' or '-') position++;
        if (basis == 16 && position + 2 < text.Length && text[position] == '0' && text[position + 1] is 'x' or 'X' &&
            LuaXIntegerDigit(text[position + 2]) is >= 0 and < 16)
            position += 2;
        int first = position;
        ulong value = 0;
        bool overflow = false;
        while (position < text.Length)
        {
            int digit = LuaXIntegerDigit(text[position]);
            if (digit < 0 || digit >= basis) break;
            if (value > (ulong.MaxValue - (uint)digit) / (uint)basis) overflow = true;
            if (!overflow) value = value * (uint)basis + (uint)digit;
            position++;
        }
        if (position == first) return null;
        while (position < text.Length && LuaXIntegerSpace(text[position])) position++;
        if (position != text.Length) return null;
        if (overflow) return (double)ulong.MaxValue;
        return (double)(negative ? unchecked(0UL - value) : value);
    }

    private void InstallLuauToNumber()
    {
        script.Globals.Set("tonumber", DynValue.NewCallback((_, args) =>
        {
            if (args.Count == 0) throw new ScriptRuntimeException("tonumber expects a value.");
            int basis = 10;
            if (args.Count > 1 && !args[1].IsNil())
            {
                if (LuaXTryNumber(args[1]) is not { } raw || !double.IsFinite(raw))
                    throw new ScriptRuntimeException("tonumber expects a numeric base.");
                double truncated = Math.Truncate(raw);
                if (truncated < 2 || truncated > 36) throw new ScriptRuntimeException("tonumber base must be between 2 and 36.");
                basis = (int)truncated;
            }

            double? result;
            if (basis == 10) result = LuaXTryNumber(args[0]);
            else
            {
                if (args[0].Type is not (DataType.String or DataType.Number) || args[0].CastToString() is not { } text)
                    throw new ScriptRuntimeException("tonumber with a nondecimal base expects a string.");
                result = LuaXUnsignedInteger(text, basis);
            }
            return result is { } number ? DynValue.NewNumber(number) : DynValue.Nil;
        }));
    }
}

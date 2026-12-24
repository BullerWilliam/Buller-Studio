using System.Globalization;
using System.Text;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private void InstallLuauStringFormatAny()
    {
        if (script.Globals.Get("string").Type != DataType.Table) return;
        var library = script.Globals.Get("string").Table;
        var original = library.Get("format");
        if (original.Type is not (DataType.Function or DataType.ClrFunction)) return;
        var factory = script.DoString("""
            local find, sub, concat = string.find, string.sub, table.concat
            local type, tostring, select, error = type, tostring, select, error
            return function(original, integerFormat, byteFormat, floatFormat)
                return function(format, ...)
                    if type(format) ~= 'string' or not find(format, '%', 1, true) then
                        return original(format, ...)
                    end
                    if #format > 1048576 then error('string.format exceeds local format limit') end
                    local count = select('#', ...)
                    local argument, position, total = 1, 1, 0
                    local pieces = {}
                    local function append(piece)
                        total = total + #piece
                        if total > 16777216 then error('string.format exceeds local result limit') end
                        pieces[#pieces + 1] = piece
                    end
                    while position <= #format do
                        local percent = find(format, '%', position, true)
                        if not percent then
                            append(sub(format, position))
                            break
                        end
                        append(sub(format, position, percent - 1))
                        local code = sub(format, percent + 1, percent + 1)
                        if code == '%' then
                            append('%')
                            position = percent + 2
                        else
                            if argument > count then error('string.format: missing argument #' .. argument) end
                            local value = select(argument, ...)
                            argument = argument + 1
                            if code == '*' then
                                append(tostring(value))
                                position = percent + 2
                            else
                                local stop = percent + 1
                                while stop <= #format and find('-+ #0123456789.', sub(format, stop, stop), 1, true) do
                                    stop = stop + 1
                                end
                                if stop > #format or sub(format, stop, stop) == '*' then error('string.format: invalid format option') end
                                local item = sub(format, percent, stop)
                                if find('diuoxX', sub(format, stop, stop), 1, true) then
                                    append(integerFormat(item, value))
                                elseif find('qsc', sub(format, stop, stop), 1, true) then
                                    append(byteFormat(item, value))
                                elseif find('eEfgG', sub(format, stop, stop), 1, true) then
                                    append(floatFormat(item, value))
                                else
                                    append(original(item, value))
                                end
                                position = stop + 1
                            end
                        end
                    end
                    return concat(pieces)
                end
            end
            """);
        library.Set("format", script.Call(factory, original, DynValue.NewCallback((_, args) => FormatLuauInteger(args)),
            DynValue.NewCallback((_, args) => FormatLuauByteString(args)),
            DynValue.NewCallback((_, args) => FormatLuauFloat(args))));
    }

    private static DynValue FormatLuauInteger(CallbackArguments args)
    {
        if (args.Count < 2 || args[0].Type != DataType.String || args[1].CastToNumber() is not { } numeric)
            throw new ScriptRuntimeException("string.format expects a number for integer formatting.");
        var number = Math.Truncate(numeric);
        var format = args[0].String;
        char code = format[^1];
        bool signed = code is 'd' or 'i';
        const double signedLimit = 9223372036854775808d, unsignedLimit = 18446744073709551616d;
        if (!double.IsFinite(number) || number < -signedLimit || number >= (signed ? signedLimit : unsignedLimit))
            throw new ScriptRuntimeException("string.format integer is outside the local 64-bit range.");
        bool negative = signed && number < 0;
        ulong magnitude = signed ? (ulong)Math.Abs(number) : number < 0 ? unchecked((ulong)(long)number) : (ulong)number;
        int cursor = 1, flags = 0;
        bool left = false, plus = false, space = false, alternate = false, zero = false;
        while (cursor < format.Length - 1 && "-+ #0".Contains(format[cursor]))
        {
            if (++flags > 5) throw new ScriptRuntimeException("string.format has too many flags.");
            switch (format[cursor++])
            {
                case '-': left = true; break;
                case '+': plus = true; break;
                case ' ': space = true; break;
                case '#': alternate = true; break;
                case '0': zero = true; break;
            }
        }
        int ReadDigits()
        {
            int digits = 0, value = 0;
            while (cursor < format.Length - 1 && format[cursor] is >= '0' and <= '9')
            {
                if (++digits > 2) throw new ScriptRuntimeException("string.format width or precision exceeds two digits.");
                value = value * 10 + format[cursor++] - '0';
            }
            return value;
        }
        int width = ReadDigits(), precision = -1;
        if (cursor < format.Length - 1 && format[cursor] == '.') { cursor++; precision = ReadDigits(); }
        if (cursor != format.Length - 1) throw new ScriptRuntimeException("string.format invalid integer format.");
        var digits = magnitude == 0 && precision == 0 ? string.Empty : code switch
        {
            'x' => magnitude.ToString("x", CultureInfo.InvariantCulture),
            'X' => magnitude.ToString("X", CultureInfo.InvariantCulture),
            'o' => Convert.ToString(unchecked((long)magnitude), 8),
            _ => magnitude.ToString(CultureInfo.InvariantCulture)
        };
        if (precision > digits.Length) digits = digits.PadLeft(precision, '0');
        string prefix = signed ? negative ? "-" : plus ? "+" : space ? " " : "" : "";
        if (alternate && magnitude != 0 && code is 'x' or 'X') prefix = code == 'x' ? "0x" : "0X";
        if (alternate && code == 'o' && (digits.Length == 0 || digits[0] != '0')) digits = "0" + digits;
        int pad = Math.Max(0, width - prefix.Length - digits.Length);
        if (left) return DynValue.NewString(prefix + digits + new string(' ', pad));
        if (zero && precision < 0) return DynValue.NewString(prefix + new string('0', pad) + digits);
        return DynValue.NewString(new string(' ', pad) + prefix + digits);
    }


    private static DynValue FormatLuauByteString(CallbackArguments args)
    {
        if (args.Count < 2 || args[0].Type != DataType.String) throw new ScriptRuntimeException("string.format expects a value.");
        string format = args[0].String;
        char code = format[^1];
        int cursor = 1, flags = 0;
        bool left = false;
        while (cursor < format.Length - 1 && "-+ #0".Contains(format[cursor]))
        {
            if (++flags > 5) throw new ScriptRuntimeException("string.format has too many flags.");
            if (format[cursor++] == '-') left = true;
        }
        int ReadDigits()
        {
            int digits = 0, value = 0;
            while (cursor < format.Length - 1 && format[cursor] is >= '0' and <= '9')
            {
                if (++digits > 2) throw new ScriptRuntimeException("string.format width or precision exceeds two digits.");
                value = value * 10 + format[cursor++] - '0';
            }
            return value;
        }
        int width = ReadDigits(), precision = -1;
        if (cursor < format.Length - 1 && format[cursor] == '.') { cursor++; precision = ReadDigits(); }
        if (cursor != format.Length - 1) throw new ScriptRuntimeException("string.format invalid string format.");
        string text;
        if (code == 'c')
        {
            double value = Math.Truncate(args[1].CastToNumber() ?? double.NaN);
            if (!double.IsFinite(value) || value < int.MinValue || value > int.MaxValue)
                throw new ScriptRuntimeException("string.format %c expects a signed 32-bit number.");
            text = ((char)(unchecked((byte)(int)value))).ToString();
        }
        else
        {
            if (args[1].Type is not (DataType.String or DataType.Number) || args[1].CastToString() is not { } input)
                throw new ScriptRuntimeException("string.format expects a string.");
            text = input;
            if (code == 'q')
            {
                if (text.Length > 16777214) throw new ScriptRuntimeException("string.format exceeds local result limit.");
                var quoted = new StringBuilder(text.Length + 2).Append('"');
                foreach (char c in text)
                {
                    switch (c)
                    {
                        case '"': case '\\': case '\n': quoted.Append('\\').Append(c); break;
                        case '\r': quoted.Append("\\r"); break;
                        case '\0': quoted.Append("\\000"); break;
                        default: quoted.Append(c); break;
                    }
                    if (quoted.Length >= 16777216) throw new ScriptRuntimeException("string.format exceeds local result limit.");
                }
                return DynValue.NewString(quoted.Append('"').ToString());
            }
            if (format.Length == 2 || (precision < 0 && text.Length >= 100)) return DynValue.NewString(text);
            int end = text.IndexOf('\0');
            if (end < 0) end = text.Length;
            if (precision >= 0) end = Math.Min(end, precision);
            text = text[..end];
        }
        return DynValue.NewString(left ? text.PadRight(width, ' ') : text.PadLeft(width, ' '));
    }


    private static DynValue FormatLuauFloat(CallbackArguments args)
    {
        if (args.Count < 2 || args[0].Type != DataType.String || args[1].CastToNumber() is not { } numeric)
            throw new ScriptRuntimeException("string.format expects a number for floating-point formatting.");
        string format = args[0].String;
        char code = format[^1];
        bool upper = code is 'E' or 'G', negative = BitConverter.DoubleToInt64Bits(numeric) < 0;
        bool left = false, plus = false, space = false, alternate = false, zero = false;
        int cursor = 1, flags = 0;
        while (cursor < format.Length - 1 && "-+ #0".Contains(format[cursor]))
        {
            if (++flags > 5) throw new ScriptRuntimeException("string.format has too many flags.");
            switch (format[cursor++])
            {
                case '-': left = true; break;
                case '+': plus = true; break;
                case ' ': space = true; break;
                case '#': alternate = true; break;
                case '0': zero = true; break;
            }
        }
        int ReadDigits()
        {
            int digits = 0, value = 0;
            while (cursor < format.Length - 1 && format[cursor] is >= '0' and <= '9')
            {
                if (++digits > 2) throw new ScriptRuntimeException("string.format width or precision exceeds two digits.");
                value = value * 10 + format[cursor++] - '0';
            }
            return value;
        }
        int width = ReadDigits(), precision = 6;
        if (cursor < format.Length - 1 && format[cursor] == '.') { cursor++; precision = ReadDigits(); }
        if (cursor != format.Length - 1) throw new ScriptRuntimeException("string.format invalid floating-point format.");
        double magnitude = Math.Abs(numeric);
        var culture = CultureInfo.InvariantCulture;
        string Fixed(int decimals) => magnitude.ToString("F" + decimals.ToString(culture), culture);
        (string Mantissa, int Exponent) ScientificParts(int decimals)
        {
            string scientific = magnitude.ToString("E" + decimals.ToString(culture), culture);
            int e = scientific.IndexOf('E');
            return (scientific[..e], int.Parse(scientific[(e + 1)..], NumberStyles.Integer, culture));
        }
        string Scientific(string mantissa, int exponent) => mantissa + (upper ? 'E' : 'e') + (exponent < 0 ? '-' : '+') + Math.Abs(exponent).ToString("D2", culture);
        static string TrimFraction(string text) => text.Contains('.') ? text.TrimEnd('0').TrimEnd('.') : text;
        string digits;
        if (!double.IsFinite(numeric)) digits = double.IsNaN(numeric) ? upper ? "NAN" : "nan" : upper ? "INF" : "inf";
        else if (code == 'f')
        {
            digits = Fixed(precision);
            if (alternate && precision == 0) digits += ".";
        }
        else if (code is 'e' or 'E')
        {
            var (mantissa, exponent) = ScientificParts(precision);
            if (alternate && precision == 0) mantissa += ".";
            digits = Scientific(mantissa, exponent);
        }
        else
        {
            precision = Math.Max(1, precision);
            var (mantissa, exponent) = ScientificParts(precision - 1);
            if (exponent < -4 || exponent >= precision)
            {
                if (!alternate) mantissa = TrimFraction(mantissa);
                else if (precision == 1) mantissa += ".";
                digits = Scientific(mantissa, exponent);
            }
            else
            {
                int decimals = Math.Max(0, precision - exponent - 1);
                digits = Fixed(decimals);
                if (!alternate) digits = TrimFraction(digits);
                else if (decimals == 0) digits += ".";
            }
        }
        string prefix = negative ? "-" : plus ? "+" : space ? " " : "";
        int padding = Math.Max(0, width - prefix.Length - digits.Length);
        if (left) return DynValue.NewString(prefix + digits + new string(' ', padding));
        if (zero && double.IsFinite(numeric)) return DynValue.NewString(prefix + new string('0', padding) + digits);
        return DynValue.NewString(new string(' ', padding) + prefix + digits);
    }

}

using System.Globalization;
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
            return function(original, integerFormat)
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
        library.Set("format", script.Call(factory, original, DynValue.NewCallback((_, args) => FormatLuauInteger(args))));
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

}

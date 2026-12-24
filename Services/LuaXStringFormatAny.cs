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
            return function(original)
                return function(format, ...)
                    if type(format) ~= 'string' or not find(format, '%*', 1, true) then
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
                                append(original(sub(format, percent, stop), value))
                                position = stop + 1
                            end
                        end
                    end
                    return concat(pieces)
                end
            end
            """);
        library.Set("format", script.Call(factory, original));
    }
}

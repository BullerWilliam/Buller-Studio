using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private void InstallLuauToString()
    {
        var original = script.Globals.Get("tostring");
        if (original.Type != DataType.ClrFunction) return;
        var getMethod = DynValue.NewCallback((context, args) => context.GetMetamethod(args[0], "__tostring"));
        var factory = script.DoString("""
            local count, type, error = select, type, error
            return function(original, getMethod)
                return function(...)
                    if count('#',...) == 0 then error('tostring expects an argument') end
                    local value = ...
                    local method = getMethod(value)
                    if method == nil then return original(value) end
                    local result = method(value)
                    local kind = type(result)
                    if kind == 'string' then return result end
                    if kind == 'number' then return original(result) end
                    error("'__tostring' must return a string")
                end
            end
            """);
        script.Globals.Set("tostring", script.Call(factory, original, getMethod));
    }
}

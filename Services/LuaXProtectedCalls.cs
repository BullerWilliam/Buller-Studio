using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private void InstallLuauProtectedCalls()
    {
        var pcall = script.Globals.Get("pcall");
        var xpcall = script.Globals.Get("xpcall");
        var factory = script.DoString("""
            local count, type, error = select, type, error
            return function(protected, withHandler)
                local function invoke(target, ...) return target(...) end
                return function(...)
                    local target, handler = ...
                    if withHandler then
                        if type(handler) ~= 'function' then error('xpcall expects an error handler function') end
                        if type(target) == 'function' then return protected(...) end
                        return protected(function(...) return invoke(target,...) end,handler,count(3,...))
                    end
                    if count('#',...) == 0 then error('pcall expects an argument') end
                    if type(target) == 'function' then return protected(...) end
                    return protected(invoke,...)
                end
            end
            """);
        script.Globals.Set("pcall", script.Call(factory, pcall, DynValue.False));
        script.Globals.Set("xpcall", script.Call(factory, xpcall, DynValue.True));
        RegisterLocalDebugBuiltin("pcall", script.Globals.Get("pcall"));
        RegisterLocalDebugBuiltin("xpcall", script.Globals.Get("xpcall"));
    }
}

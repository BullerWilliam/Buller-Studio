using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private void InstallLuauRawArguments()
    {
        var factory = script.DoString("""
            local count, error, type = select, error, type
            return function(original, name, minimum)
                return function(...)
                    if count('#',...)<minimum then error(name..' has missing arguments') end
                    if name=='rawlen' then
                        local t=type((...))
                        if t~='table' and t~='string' then error('rawlen expects table or string') end
                    end
                    return original(...)
                end
            end
            """);
        foreach (var (name, minimum) in new[] { ("rawset", 3), ("rawget", 2), ("rawequal", 2), ("rawlen", 1), ("setmetatable", 2) })
        {
            var native = script.Globals.Get(name);
            if (native.Type is DataType.Function or DataType.ClrFunction)
                script.Globals.Set(name, script.Call(factory, native, DynValue.NewString(name), DynValue.NewNumber(minimum)));
        }
    }
}

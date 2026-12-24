using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private void InstallLuauRawIteration()
    {
        Table RequireTable(CallbackArguments args)
        {
            if (args.Count == 0 || args[0].Type != DataType.Table || TryGetLocalVector(args[0], out var ignored) || IsLocalBuffer(args[0]))
                throw new ScriptRuntimeException("iteration expects a table.");
            return args[0].Table;
        }
        var next = script.DoString("""
            local next = next
            return function(t,k)
                local key,value=next(t,k)
                if key==nil then return nil end
                return key,value
            end
            """);
        var rawNext = script.Call(script.DoString("""
            return function(validate, next)
                return function(t,k)
                    validate(t)
                    return next(t,k)
                end
            end
            """), DynValue.NewCallback((_, args) => { RequireTable(args); return DynValue.Void; }), next);
        var rawINext = DynValue.NewCallback((_, args) =>
        {
            var table = RequireTable(args);
            var number = args.Count > 1 && args[1].Type is DataType.Number or DataType.String
                ? Math.Truncate(args[1].CastToNumber() ?? double.NaN) : double.NaN;
            if (!double.IsFinite(number) || number < int.MinValue || number > int.MaxValue)
                throw new ScriptRuntimeException("ipairs iterator expects a signed 32-bit index.");
            if (number == int.MaxValue) return DynValue.Void;
            var key = DynValue.NewNumber(number + 1);
            var value = table.Get(key);
            return value.IsNil() ? DynValue.Void : DynValue.NewTuple(key, value);
        }, "ipairs iterator");
        script.Globals.Set("next", rawNext);
        script.Globals.Set("pairs", DynValue.NewCallback((_, args) =>
        {
            RequireTable(args);
            return DynValue.NewTuple(rawNext, args[0], DynValue.Nil);
        }, "pairs"));
        script.Globals.Set("ipairs", DynValue.NewCallback((_, args) =>
        {
            RequireTable(args);
            return DynValue.NewTuple(rawINext, args[0], DynValue.NewNumber(0));
        }, "ipairs"));
    }
}

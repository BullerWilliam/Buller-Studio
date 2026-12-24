using System.Runtime.CompilerServices;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private readonly ConditionalWeakTable<Table, object> localScriptEnvironments = new();

    private void InstallLuauEnvironment()
    {
        script.Globals.Set("getfenv", DynValue.NewCallback((context, args) =>
        {
            Table? environment = null;
            var target = args.Count == 0 ? DynValue.Nil : args[0];
            if (target.IsNil() || (target.Type is DataType.Number or DataType.String &&
                target.CastToNumber() is { } level && Math.Truncate(level) == 1))
            {
                environment = context.CurrentGlobalEnv;
            }
            else if (target.Type == DataType.Function && ReferenceEquals(target.Function.OwnerScript, script))
            {
                var function = target.Function;
                for (int i = 0; i < function.GetUpvaluesCount(); i++)
                {
                    if (function.GetUpvalueName(i) != "_ENV") continue;
                    var value = function.GetUpvalue(i);
                    if (value.Type == DataType.Table) environment = value.Table;
                    break;
                }
            }
            else
            {
                throw new ScriptRuntimeException("local getfenv supports the current caller (level 1) or a user Lua function.");
            }

            if (environment is null || !localScriptEnvironments.TryGetValue(environment, out var ignored))
                throw new ScriptRuntimeException("getfenv cannot expose an internal or unavailable environment.");
            return DynValue.NewTable(environment);
        }, "getfenv"));
    }
}

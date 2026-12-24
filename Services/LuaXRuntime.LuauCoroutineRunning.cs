using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private void InstallLuauCoroutineRunning()
    {
        var coroutine = script.Globals.Get("coroutine");
        if (coroutine.Type != DataType.Table) return;
        var native = coroutine.Table.Get("running");
        if (native.Type is not (DataType.Function or DataType.ClrFunction)) return;
        var factory = script.DoString("""
            return function(native)
                return function()
                    local thread, main = native()
                    if main then return nil end
                    return thread
                end
            end
            """);
        coroutine.Table.Set("running", script.Call(factory, native));
    }
}

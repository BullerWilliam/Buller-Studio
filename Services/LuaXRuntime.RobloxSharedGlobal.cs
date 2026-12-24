using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private void ResetLocalSharedGlobal() => script.Globals.Set("shared", DynValue.NewTable(new Table(script)));
}

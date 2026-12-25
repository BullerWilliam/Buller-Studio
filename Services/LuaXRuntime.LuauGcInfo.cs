using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private void InstallLocalGcInfo()
    {
        script.Globals.Set("gcinfo", DynValue.NewCallback((_, _) =>
            DynValue.NewNumber(Math.Max(0, GC.GetTotalMemory(false) / 1024d)), "gcinfo"));
    }
}

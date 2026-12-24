using System.Diagnostics;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private void InstallLuauOsClockDifference()
    {
        if (script.Globals.Get("os").Type != DataType.Table) return;
        var library = script.Globals.Get("os").Table;
        long baseline = Stopwatch.GetTimestamp();
        library.Set("clock", DynValue.NewCallback((_, _) =>
            DynValue.NewNumber((Stopwatch.GetTimestamp() - baseline) / (double)Stopwatch.Frequency)));
        library.Set("difftime", DynValue.NewCallback((_, args) =>
        {
            long Timestamp(int index, bool optional)
            {
                if (optional && (args.Count <= index || args[index].IsNil())) return 0;
                if (args.Count <= index || args[index].Type is not (DataType.Number or DataType.String) ||
                    args[index].CastToNumber() is not { } number || !double.IsFinite(number) ||
                    Math.Abs(number) > 9007199254740991d)
                    throw new ScriptRuntimeException("os.difftime expects a finite timestamp within the local exact integer range.");
                return (long)Math.Truncate(number);
            }
            return DynValue.NewNumber(Timestamp(0, false) - (double)Timestamp(1, true));
        }));
    }
}

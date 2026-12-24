using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private void InstallLuauSelect()
    {
        script.Globals.Set("select", DynValue.NewCallback((_, args) =>
        {
            if (args.Count == 0) throw new ScriptRuntimeException("select expects an index.");
            if (args[0].Type == DataType.String && args[0].String.StartsWith('#'))
                return DynValue.NewNumber(args.Count - 1);
            var numeric = args[0].Type is DataType.Number or DataType.String
                ? Math.Truncate(args[0].CastToNumber() ?? double.NaN) : double.NaN;
            if (!double.IsFinite(numeric) || numeric < int.MinValue || numeric > int.MaxValue)
                throw new ScriptRuntimeException("select expects a signed 32-bit index.");
            int start = (int)numeric;
            if (start < 0) start += args.Count;
            if (start < 1) throw new ScriptRuntimeException("select index out of range.");
            if (start >= args.Count) return DynValue.Void;
            if (start == args.Count - 1) return args[start];
            var values = new DynValue[args.Count - start];
            for (int i = start; i < args.Count; i++) values[i - start] = args[i];
            return DynValue.NewTuple(values);
        }, "select"));
    }
}

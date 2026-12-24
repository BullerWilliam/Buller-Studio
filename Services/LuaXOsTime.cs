using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private void InstallLuauOsTime()
    {
        if (script.Globals.Get("os").Type != DataType.Table) return;
        var library = script.Globals.Get("os").Table;
        library.Set("time", DynValue.NewCallback((_, args) =>
        {
            if (args.Count == 0 || args[0].IsNil())
                return DynValue.NewNumber(DateTimeOffset.UtcNow.ToUnixTimeSeconds());
            if (args[0].Type != DataType.Table || runtimeTypeTags.TryGetValue(args[0].Table, out var ignored))
                throw new ScriptRuntimeException("os.time expects an ordinary date table.");
            var fields = args[0].Table;

            long Field(string name, int? fallback)
            {
                var value = fields.Get(name);
                if (value.Type is not (DataType.Number or DataType.String) || value.CastToNumber() is not { } number)
                {
                    if (fallback.HasValue) return fallback.Value;
                    throw new ScriptRuntimeException($"os.time date table is missing numeric field '{name}'.");
                }
                if (!double.IsFinite(number) || Math.Truncate(number) < int.MinValue || Math.Truncate(number) > int.MaxValue)
                    throw new ScriptRuntimeException($"os.time field '{name}' is outside the local Int32 range.");
                return (long)Math.Truncate(number);
            }

            long year = Field("year", null), month = Field("month", null), day = Field("day", null);
            long hour = Field("hour", 12), minute = Field("min", 0), second = Field("sec", 0);
            long monthIndex = (year - 1) * 12 + month - 1;
            if (monthIndex < 0 || monthIndex >= 9999L * 12) return DynValue.Nil;
            try
            {
                var first = new DateTimeOffset((int)(monthIndex / 12) + 1, (int)(monthIndex % 12) + 1,
                    1, 0, 0, 0, TimeSpan.Zero);
                var calendar = first.AddDays(day - 1);
                long midnight = calendar.ToUnixTimeSeconds();
                if (midnight < 0) return DynValue.Nil;
                long timestamp = midnight + hour * 3600 + minute * 60 + second;
                return timestamp is >= 0 and <= 253402300799L ? DynValue.NewNumber(timestamp) : DynValue.Nil;
            }
            catch (ArgumentOutOfRangeException)
            {
                return DynValue.Nil;
            }
        }));
    }
}

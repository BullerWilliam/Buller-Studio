using System.Globalization;
using System.Text;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private void InstallLuauOsDate()
    {
        if (script.Globals.Get("os").Type != DataType.Table) return;
        var library = script.Globals.Get("os").Table;
        library.Set("date", DynValue.NewCallback((_, args) =>
        {
            string format = "%c";
            if (args.Count > 0 && !args[0].IsNil())
            {
                if (args[0].Type is not (DataType.String or DataType.Number) || args[0].CastToString() is not { } text)
                    throw new ScriptRuntimeException("os.date expects a format string.");
                format = text;
            }
            if (format.Length > 16384) throw new ScriptRuntimeException("os.date format exceeds local length limit.");
            int terminator = format.IndexOf('\0');
            if (terminator >= 0) format = format[..terminator];
            bool universal = format.StartsWith('!');
            if (universal) format = format[1..];
            long timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            if (args.Count > 1 && !args[1].IsNil())
            {
                if (args[1].Type is not (DataType.Number or DataType.String) || args[1].CastToNumber() is not { } number ||
                    !double.IsFinite(number))
                    throw new ScriptRuntimeException("os.date expects a finite numeric timestamp.");
                double seconds = Math.Truncate(number);
                if (seconds < -62135596800L || seconds > 253402300799L) return DynValue.Nil;
                timestamp = (long)seconds;
            }
            if (!universal && timestamp < 0) return DynValue.Nil;

            DateTimeOffset date;
            bool daylight = false;
            TimeZoneInfo zone = TimeZoneInfo.Local;
            try
            {
                var utc = DateTimeOffset.FromUnixTimeSeconds(timestamp);
                date = universal ? utc : utc.ToOffset(zone.GetUtcOffset(utc));
                if (!universal) daylight = zone.IsDaylightSavingTime(utc);
            }
            catch (ArgumentException) { return DynValue.Nil; }

            int weekday = (int)date.DayOfWeek;
            if (format == "*t")
            {
                var table = new Table(script);
                table.Set("year", DynValue.NewNumber(date.Year));
                table.Set("month", DynValue.NewNumber(date.Month));
                table.Set("day", DynValue.NewNumber(date.Day));
                table.Set("hour", DynValue.NewNumber(date.Hour));
                table.Set("min", DynValue.NewNumber(date.Minute));
                table.Set("sec", DynValue.NewNumber(date.Second));
                table.Set("wday", DynValue.NewNumber(weekday + 1));
                table.Set("yday", DynValue.NewNumber(date.DayOfYear));
                table.Set("isdst", DynValue.NewBoolean(daylight));
                return DynValue.NewTable(table);
            }

            var culture = CultureInfo.InvariantCulture;
            string Number(int n, int digits = 1) => n.ToString("D" + digits, culture);
            string DateFormat(string pattern) => date.ToString(pattern, culture);
            string Offset()
            {
                int minutes = (int)date.Offset.TotalMinutes;
                int absolute = Math.Abs(minutes);
                return (minutes < 0 ? "-" : "+") + Number(absolute / 60, 2) + Number(absolute % 60, 2);
            }
            string Token(char token) => token switch
            {
                'a' => DateFormat("ddd"),
                'A' => DateFormat("dddd"),
                'b' => DateFormat("MMM"),
                'B' => DateFormat("MMMM"),
                'c' => DateFormat("ddd MMM") + " " + Number(date.Day).PadLeft(2) + " " + DateFormat("HH:mm:ss yyyy"),
                'd' => Number(date.Day, 2),
                'H' => Number(date.Hour, 2),
                'I' => Number((date.Hour + 11) % 12 + 1, 2),
                'j' => Number(date.DayOfYear, 3),
                'm' => Number(date.Month, 2),
                'M' => Number(date.Minute, 2),
                'p' => date.Hour < 12 ? "AM" : "PM",
                'S' => Number(date.Second, 2),
                'U' => Number((date.DayOfYear - 1 + 7 - weekday) / 7, 2),
                'w' => Number(weekday),
                'W' => Number((date.DayOfYear - 1 + 7 - (weekday + 6) % 7) / 7, 2),
                'x' => DateFormat("MM/dd/yy"),
                'X' => DateFormat("HH:mm:ss"),
                'y' => Number(date.Year % 100, 2),
                'Y' => Number(date.Year, 4),
                'z' => Offset(),
                'Z' => universal ? "UTC" : daylight ? zone.DaylightName : zone.StandardName,
                '%' => "%",
                _ => throw new ScriptRuntimeException("os.date invalid conversion specifier.")
            };
            var result = new StringBuilder();
            for (int i = 0; i < format.Length; i++)
            {
                if (format[i] == '%' && i + 1 < format.Length) result.Append(Token(format[++i]));
                else result.Append(format[i]);
            }
            return DynValue.NewString(result.ToString());
        }));
    }
}

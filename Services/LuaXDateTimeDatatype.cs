using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private const long RobloxDateTimeMinMillis = -17987443200000L;
    private const long RobloxDateTimeMaxMillis = 253402300799999L;
    private const long DateTimeSafeInteger = 9007199254740991L;
    private sealed record LocalDateTimeValue(long Milliseconds);
    private readonly ConditionalWeakTable<Table, LocalDateTimeValue> localDateTimes = new();
    private Table dateTimeMetatable = null!;

    private static ScriptRuntimeException DateTimeError(string message) => new($"DateTime: {message}");

    private static bool ValidDateTimeMillis(long millis) => millis is >= RobloxDateTimeMinMillis and <= RobloxDateTimeMaxMillis;

    private DynValue DateTimeValue(long millis)
    {
        if (!ValidDateTimeMillis(millis)) throw DateTimeError("timestamp outside supported years 1400–9999.");
        var handle = new Table(script);
        localDateTimes.Add(handle, new LocalDateTimeValue(millis));
        runtimeTypeTags.Add(handle, new LuaXTypeTag("DateTime"));
        handle.MetaTable = dateTimeMetatable;
        handle.ReadOnly = true;
        return DynValue.NewTable(handle);
    }

    private bool TryGetDateTime(DynValue value, out long millis)
    {
        if (value.Type == DataType.Table && localDateTimes.TryGetValue(value.Table, out var stored))
        {
            millis = stored.Milliseconds;
            return true;
        }
        millis = 0;
        return false;
    }

    private long DateTimeReceiver(CallbackArguments args)
    {
        if (args.Count > 0 && TryGetDateTime(args[0], out var millis)) return millis;
        throw DateTimeError("expected a DateTime receiver.");
    }

    private static long CalendarComponent(CallbackArguments args, int index, long fallback)
    {
        if (args.Count <= index || args[index].IsNil()) return fallback;
        var value = args[index];
        if (value.Type != DataType.Number || !double.IsFinite(value.Number)) throw DateTimeError("expected finite numeric calendar components.");
        double number = Math.Floor(value.Number);
        if (number < -DateTimeSafeInteger || number > DateTimeSafeInteger) throw DateTimeError("calendar component outside local exact integer range.");
        return (long)number;
    }

    private DynValue DateTimeFromCalendar(CallbackArguments args, bool local)
    {
        if (args.Count > 7) throw DateTimeError("expected at most seven calendar components.");
        long year = CalendarComponent(args, 0, 1970);
        long month = CalendarComponent(args, 1, 1);
        long day = CalendarComponent(args, 2, 1);
        long hour = CalendarComponent(args, 3, 0);
        long minute = CalendarComponent(args, 4, 0);
        long second = CalendarComponent(args, 5, 0);
        long millisecond = CalendarComponent(args, 6, 0);
        if (year < 1400 || year > 9999 || month < 1 || month > 12 || day < 1 || day > 31)
            throw DateTimeError("invalid year, month or day.");

        try
        {
            var midnight = new DateTime((int)year, (int)month, (int)day, 0, 0, 0, DateTimeKind.Unspecified);
            long offset = checked(hour * 3600000L + minute * 60000L + second * 1000L + millisecond);
            var time = new DateTime(checked(midnight.Ticks + offset * TimeSpan.TicksPerMillisecond), DateTimeKind.Unspecified);
            if (time.Year < 1400) throw DateTimeError("calendar year outside supported range.");
            if (local)
            {
                var zone = TimeZoneInfo.Local;
                if (zone.IsInvalidTime(time)) throw DateTimeError("local calendar time does not exist in the host time zone.");
                if (zone.IsAmbiguousTime(time)) throw DateTimeError("ambiguous local calendar time in the host time zone.");
                return DateTimeValue(new DateTimeOffset(time, zone.GetUtcOffset(time)).ToUnixTimeMilliseconds());
            }
            return DateTimeValue(new DateTimeOffset(time, TimeSpan.Zero).ToUnixTimeMilliseconds());
        }
        catch (Exception exception) when (exception is ArgumentException or OverflowException)
        {
            throw DateTimeError("invalid or out-of-range calendar date.");
        }
    }

    private static long DateTimeTimestamp(CallbackArguments args, bool seconds)
    {
        if (args.Count == 0) return 0;
        if (args.Count != 1 || args[0].Type != DataType.Number) throw DateTimeError("expected one numeric Unix timestamp.");
        double timestamp = args[0].Number;
        long minimum = seconds ? RobloxDateTimeMinMillis / 1000 : RobloxDateTimeMinMillis;
        long maximum = seconds ? RobloxDateTimeMaxMillis / 1000 : RobloxDateTimeMaxMillis;
        if (!double.IsFinite(timestamp) || timestamp != Math.Truncate(timestamp) || timestamp < minimum || timestamp > maximum)
            throw DateTimeError("expected an integral Unix timestamp in the supported range.");
        return seconds ? (long)timestamp * 1000L : (long)timestamp;
    }

    private static DateTimeOffset LocalDateTimeOffset(long millis, bool local)
    {
        var utc = DateTimeOffset.FromUnixTimeMilliseconds(millis);
        if (!local) return utc;
        try
        {
            var value = utc.ToOffset(TimeZoneInfo.Local.GetUtcOffset(utc));
            if (value.Year < 1400) throw DateTimeError("local calendar year outside supported range.");
            return value;
        }
        catch (ArgumentException)
        {
            throw DateTimeError("local calendar time outside supported range.");
        }
    }

    private DynValue DateTimeCalendarTable(long millis, bool local)
    {
        var date = LocalDateTimeOffset(millis, local);
        var table = new Table(script);
        table.Set("Year", DynValue.NewNumber(date.Year));
        table.Set("Month", DynValue.NewNumber(date.Month));
        table.Set("Day", DynValue.NewNumber(date.Day));
        table.Set("Hour", DynValue.NewNumber(date.Hour));
        table.Set("Minute", DynValue.NewNumber(date.Minute));
        table.Set("Second", DynValue.NewNumber(date.Second));
        table.Set("Millisecond", DynValue.NewNumber(date.Millisecond));
        return DynValue.NewTable(table);
    }

    private static string FormatDateTimeTokens(DateTimeOffset date, string format, string locale)
    {
        if (format.Length > 4096) throw DateTimeError("format exceeds the local 4096-character limit.");
        var result = new StringBuilder();
        var culture = CultureInfo.InvariantCulture;
        string Number(int number, int width = 1) => number.ToString("D" + width, culture);
        int hour12 = (date.Hour + 11) % 12 + 1;
        string Token(string token)
        {
            string? numeric = token switch
            {
                "YY" => Number(date.Year % 100, 2), "YYYY" => Number(date.Year, 4),
                "M" => Number(date.Month), "MM" => Number(date.Month, 2),
                "D" => Number(date.Day), "DD" => Number(date.Day, 2),
                "DDD" => Number(date.DayOfYear), "DDDD" => Number(date.DayOfYear, 3),
                "d" => Number((int)date.DayOfWeek),
                "H" => Number(date.Hour), "HH" => Number(date.Hour, 2),
                "h" => Number(hour12), "hh" => Number(hour12, 2),
                "m" => Number(date.Minute), "mm" => Number(date.Minute, 2),
                "s" => Number(date.Second), "ss" => Number(date.Second, 2),
                "S" => Number(date.Millisecond / 100), "SS" => Number(date.Millisecond / 10, 2),
                "SSS" => Number(date.Millisecond, 3),
                _ => null
            };
            if (numeric is not null) return numeric;
            if (locale == "zh-cn")
            {
                string weekday = "日一二三四五六"[(int)date.DayOfWeek].ToString();
                string[] monthNames = ["一", "二", "三", "四", "五", "六", "七", "八", "九", "十", "十一", "十二"];
                string period = (date.Hour * 60 + date.Minute) switch
                {
                    < 360 => "凌晨",
                    < 540 => "早上",
                    < 690 => "上午",
                    < 750 => "中午",
                    < 1080 => "下午",
                    _ => "晚上"
                };
                string? composite = token switch
                {
                    "LT" => "HH:mm", "LTS" => "HH:mm:ss",
                    "L" => "YYYY/MM/DD", "l" => "YYYY/M/D",
                    "LL" or "ll" => "YYYY年M月D日",
                    "LLL" => "YYYY年M月D日Ah点mm分",
                    "lll" => "YYYY年M月D日 HH:mm",
                    "LLLL" => "YYYY年M月D日ddddAh点mm分",
                    "llll" => "YYYY年M月D日dddd HH:mm",
                    _ => null
                };
                if (composite is not null) return FormatDateTimeTokens(date, composite, locale);
                return token switch
                {
                    "MMM" => Number(date.Month) + "月",
                    "MMMM" => monthNames[date.Month - 1] + "月",
                    "dd" => weekday,
                    "ddd" => "周" + weekday,
                    "dddd" => "星期" + weekday,
                    "A" or "a" => period,
                    _ => throw DateTimeError($"unsupported format token {token}.")
                };
            }
            if (locale == "da-dk")
            {
                var danish = CultureInfo.GetCultureInfo("da-DK");
                string month = danish.DateTimeFormat.GetMonthName(date.Month);
                string weekday = danish.DateTimeFormat.GetDayName(date.DayOfWeek);
                return token switch
                {
                    "MMM" => month[..3], "MMMM" => month,
                    "dd" => weekday[..2], "ddd" => weekday[..3], "dddd" => weekday,
                    "A" => date.Hour < 12 ? "AM" : "PM",
                    "a" => date.Hour < 12 ? "am" : "pm",
                    "LT" => FormatDateTimeTokens(date, "HH:mm", locale),
                    "LTS" => FormatDateTimeTokens(date, "HH:mm:ss", locale),
                    "L" => FormatDateTimeTokens(date, "DD.MM.YYYY", locale),
                    "l" => FormatDateTimeTokens(date, "D.M.YYYY", locale),
                    "LL" => FormatDateTimeTokens(date, "D. MMMM YYYY", locale),
                    "ll" => FormatDateTimeTokens(date, "D. MMM YYYY", locale),
                    "LLL" => FormatDateTimeTokens(date, "D. MMMM YYYY HH:mm", locale),
                    "lll" => FormatDateTimeTokens(date, "D. MMM YYYY HH:mm", locale),
                    "LLLL" => FormatDateTimeTokens(date, "dddd [d.] D. MMMM YYYY [kl.] HH:mm", locale),
                    "llll" => FormatDateTimeTokens(date, "ddd [d.] D. MMM YYYY [kl.] HH:mm", locale),
                    _ => throw DateTimeError($"unsupported format token {token}.")
                };
            }
            if (locale != "en-us") throw DateTimeError($"token {token} is not implemented for this locale.");
            return token switch
            {
                "MMM" => date.ToString("MMM", culture),
                "MMMM" => date.ToString("MMMM", culture),
                "dd" => date.ToString("ddd", culture)[..2],
                "ddd" => date.ToString("ddd", culture),
                "dddd" => date.ToString("dddd", culture),
                "A" => date.Hour < 12 ? "AM" : "PM",
                "a" => date.Hour < 12 ? "am" : "pm",
                "LT" => FormatDateTimeTokens(date, "h:mm A", locale),
                "LTS" => FormatDateTimeTokens(date, "h:mm:ss A", locale),
                "L" => FormatDateTimeTokens(date, "MM/DD/YYYY", locale),
                "l" => FormatDateTimeTokens(date, "M/D/YYYY", locale),
                "LL" => FormatDateTimeTokens(date, "MMMM D, YYYY", locale),
                "ll" => FormatDateTimeTokens(date, "MMM D, YYYY", locale),
                "LLL" => FormatDateTimeTokens(date, "MMMM D, YYYY h:mm A", locale),
                "lll" => FormatDateTimeTokens(date, "MMM D, YYYY h:mm A", locale),
                "LLLL" => FormatDateTimeTokens(date, "dddd, MMMM D, YYYY h:mm A", locale),
                "llll" => FormatDateTimeTokens(date, "ddd, MMM D, YYYY h:mm A", locale),
                _ => throw DateTimeError($"unsupported format token {token}.")
            };
        }
        for (int i = 0; i < format.Length;)
        {
            char current = format[i];
            if (current == '[')
            {
                int end = format.IndexOf(']', i + 1);
                if (end < 0) throw DateTimeError("unterminated bracketed format literal.");
                result.Append(format, i + 1, end - i - 1);
                i = end + 1;
            }
            else if (char.IsAsciiLetter(current))
            {
                int end = i + 1;
                if (current == 'L' && end < format.Length && format[end] == 'T')
                {
                    end++;
                    if (end < format.Length && format[end] == 'S') end++;
                }
                else while (end < format.Length && format[end] == current) end++;
                result.Append(Token(format[i..end]));
                i = end;
            }
            else
            {
                result.Append(current);
                i++;
            }
        }
        return result.ToString();
    }

    private DynValue DateTimeFormat(CallbackArguments args, bool local)
    {
        if (args.Count != 3 || args[1].Type != DataType.String || args[2].Type != DataType.String)
            throw DateTimeError("expected format and locale strings.");
        string locale = args[2].String.ToLowerInvariant();
        if (locale is not ("en-us" or "da-dk" or "zh-cn"))
            throw DateTimeError("unsupported locale; en-US, da-DK and zh-CN supported.");
        return DynValue.NewString(FormatDateTimeTokens(LocalDateTimeOffset(DateTimeReceiver(args), local), args[1].String, locale));
    }

    private void InstallRobloxDateTime()
    {
        var methods = new Table(script);
        methods.Set("ToUniversalTime", DynValue.NewCallback((_, args) =>
        {
            if (args.Count != 1) throw DateTimeError("ToUniversalTime expects no arguments.");
            return DateTimeCalendarTable(DateTimeReceiver(args), false);
        }));
        methods.Set("ToLocalTime", DynValue.NewCallback((_, args) =>
        {
            if (args.Count != 1) throw DateTimeError("ToLocalTime expects no arguments.");
            return DateTimeCalendarTable(DateTimeReceiver(args), true);
        }));
        methods.Set("ToIsoDate", DynValue.NewCallback((_, args) =>
        {
            if (args.Count != 1) throw DateTimeError("ToIsoDate expects no arguments.");
            var date = DateTimeOffset.FromUnixTimeMilliseconds(DateTimeReceiver(args));
            return DynValue.NewString(date.ToString(date.Millisecond == 0 ? "yyyy-MM-dd'T'HH:mm:ss'Z'" : "yyyy-MM-dd'T'HH:mm:ss.fff'Z'", CultureInfo.InvariantCulture));
        }));
        methods.Set("FormatUniversalTime", DynValue.NewCallback((_, args) => DateTimeFormat(args, false)));
        methods.Set("FormatLocalTime", DynValue.NewCallback((_, args) => DateTimeFormat(args, true)));
        methods.ReadOnly = true;
        dateTimeMetatable = new Table(script);
        dateTimeMetatable.Set("__index", DynValue.NewCallback((_, args) =>
        {
            var millis = DateTimeReceiver(args);
            if (args.Count < 2 || args[1].Type != DataType.String) return DynValue.Nil;
            return args[1].String switch
            {
                "UnixTimestampMillis" => DynValue.NewNumber(millis),
                "UnixTimestamp" => DynValue.NewNumber(DateTimeOffset.FromUnixTimeMilliseconds(millis).ToUnixTimeSeconds()),
                _ => methods.Get(args[1].String)
            };
        }));
        dateTimeMetatable.Set("__eq", DynValue.NewCallback((_, args) =>
            DynValue.NewBoolean(args.Count >= 2 && TryGetDateTime(args[0], out var left) && TryGetDateTime(args[1], out var right) && left == right)));
        dateTimeMetatable.Set("__tostring", DynValue.NewCallback((_, args) =>
            DynValue.NewString(DateTimeReceiver(args).ToString(CultureInfo.InvariantCulture))));
        dateTimeMetatable.Set("__metatable", DynValue.False);
        dateTimeMetatable.ReadOnly = true;

        var library = new Table(script);
        library.Set("now", DynValue.NewCallback((_, args) =>
        {
            if (args.Count != 0) throw DateTimeError("now expects no arguments.");
            return DateTimeValue(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
        }));
        library.Set("fromUnixTimestamp", DynValue.NewCallback((_, args) => DateTimeValue(DateTimeTimestamp(args, true))));
        library.Set("fromUnixTimestampMillis", DynValue.NewCallback((_, args) => DateTimeValue(DateTimeTimestamp(args, false))));
        library.Set("fromUniversalTime", DynValue.NewCallback((_, args) => DateTimeFromCalendar(args, false)));
        library.Set("fromLocalTime", DynValue.NewCallback((_, args) => DateTimeFromCalendar(args, true)));
        string[] isoFormats =
        [
            "yyyy-MM-dd'T'HH:mm:ss'Z'", "yyyy-MM-dd'T'HH:mm:ss.f'Z'",
            "yyyy-MM-dd'T'HH:mm:ss.ff'Z'", "yyyy-MM-dd'T'HH:mm:ss.fff'Z'"
        ];
        library.Set("fromIsoDate", DynValue.NewCallback((_, args) =>
        {
            if (args.Count == 0) return DynValue.Nil;
            if (args.Count != 1 || args[0].Type != DataType.String) throw DateTimeError("fromIsoDate expects one ISO date string.");
            if (!DateTimeOffset.TryParseExact(args[0].String, isoFormats, CultureInfo.InvariantCulture,
                    DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var parsed)) return DynValue.Nil;
            long millis = parsed.ToUnixTimeMilliseconds();
            return ValidDateTimeMillis(millis) ? DateTimeValue(millis) : DynValue.Nil;
        }));
        library.ReadOnly = true;
        script.Globals.Set("DateTime", DynValue.NewTable(library));
    }
}

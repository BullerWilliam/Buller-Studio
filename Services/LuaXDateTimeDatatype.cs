using System.Globalization;
using System.Runtime.CompilerServices;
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

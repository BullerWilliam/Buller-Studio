using System.Numerics;
using System.Text;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private const int StringPackLimit = 16 * 1024 * 1024;

    private void InstallLuauStringPack()
    {
        if (script.Globals.Get("string").Type != DataType.Table) return;
        var library = script.Globals.Get("string").Table;
        library.Set("pack", DynValue.NewCallback((_, args) => ProcessStringPack(args, 'p')));
        library.Set("packsize", DynValue.NewCallback((_, args) => ProcessStringPack(args, 's')));
        library.Set("unpack", DynValue.NewCallback((_, args) => ProcessStringPack(args, 'u')));
    }

    private static ScriptRuntimeException StringPackError(string message) => new($"string packing: {message}");

    private static string PackStringArgument(CallbackArguments args, int index, bool binary)
    {
        var value = args.Count > index ? args[index] : DynValue.Nil;
        var str = value.Type is DataType.String or DataType.Number ? value.CastToString() : null;
        if (str == null) throw StringPackError("expected string");
        if (binary && str.Any(ch => ch > 255)) throw StringPackError("binary strings require one-byte characters");
        return str;
    }

    private static double PackNumberArgument(CallbackArguments args, int index)
    {
        if (args.Count > index && args[index].CastToNumber() is { } number) return number;
        throw StringPackError("expected number");
    }

    private readonly record struct PackField(char Kind, int Width, int Alignment, bool BigEndian);

    private static IEnumerable<PackField> ParsePackFormat(string format)
    {
        var big = false;
        int alignment = 1, index = 0;
        int ReadWidth(int fallback, int maximum)
        {
            if (index >= format.Length || format[index] is < '0' or > '9') return fallback;
            int width = 0;
            while (index < format.Length && format[index] is >= '0' and <= '9')
            {
                if (width > (maximum - (format[index] - '0')) / 10) throw StringPackError("format size too large");
                width = width * 10 + format[index++] - '0';
                if (width > maximum) throw StringPackError("format size too large");
            }
            return width;
        }

        PackField ReadField(char option)
        {
            var width = option switch
            {
                'b' or 'B' or 'x' => 1,
                'h' or 'H' => 2,
                'l' or 'L' => 8,
                'j' or 'J' or 'T' or 'f' => 4,
                'd' or 'n' => 8,
                'i' or 'I' => ReadWidth(4, 16),
                's' => ReadWidth(4, 16),
                'c' => ReadWidth(-1, StringPackLimit),
                'z' => 0,
                _ => throw StringPackError($"unknown format option '{option}'")
            };
            if (width < 0 || (option is 'i' or 'I' or 's' && width == 0)) throw StringPackError("invalid format width");
            int align = option is 'c' or 'z' or 'x' ? 1 : Math.Min(width, alignment);
            if ((align & (align - 1)) != 0) throw StringPackError("alignment must be a power of two");
            return new PackField(option, width, align, big);
        }

        while (index < format.Length)
        {
            var option = format[index++];
            switch (option)
            {
                case ' ': continue;
                case '<': case '=': big = false; continue;
                case '>': big = true; continue;
                case '!':
                    alignment = ReadWidth(8, 16);
                    if (alignment == 0 || (alignment & (alignment - 1)) != 0) throw StringPackError("invalid maximum alignment");
                    continue;
                case 'X':
                    while (index < format.Length && format[index] == ' ') index++;
                    if (index >= format.Length || format[index] is 'c' or 'z' or 'x') throw StringPackError("invalid alignment option");
                    var next = ReadField(format[index++]);
                    yield return next with { Kind = 'X', Width = 0 };
                    continue;
                default: yield return ReadField(option); break;
            }
        }
    }

    private static DynValue ProcessStringPack(CallbackArguments args, char mode)
    {
        var format = PackStringArgument(args, 0, false);
        var input = mode == 'u' ? PackStringArgument(args, 1, true) : "";
        var bytes = mode == 'u' ? Encoding.Latin1.GetBytes(input) : Array.Empty<byte>();
        var output = new List<byte>();
        var result = new List<DynValue>();
        int pos = 0, arg = 1;
        if (mode == 'u' && args.Count > 2 && !args[2].IsNil())
        {
            var offset = Math.Truncate(PackNumberArgument(args, 2));
            if (!double.IsFinite(offset) || offset < int.MinValue || offset > int.MaxValue)
                throw StringPackError("invalid starting position");
            if (offset < 0) offset += input.Length + 1L;
            offset = Math.Max(1, offset);
            if (offset > input.Length + 1L) throw StringPackError("starting position out of range");
            pos = (int)offset - 1;
        }
        void Advance(int count)
        {
            if (count < 0 || (mode == 'u' ? count > bytes.Length - pos : count > StringPackLimit - pos))
                throw StringPackError("packed data exceeds available size or 16 MiB limit");
            if (mode == 'p') for (int i = 0; i < count; i++) output.Add(0);
            pos += count;
        }
        void Write(byte[] data)
        {
            int start = pos;
            Advance(data.Length);
            for (int i = 0; i < data.Length; i++) output[start + i] = data[i];
        }
        byte[] Read(int count)
        {
            int start = pos;
            Advance(count);
            return bytes.AsSpan(start, count).ToArray();
        }
        byte[] EncodeInteger(BigInteger number, int width, bool signed, bool big)
        {
            BigInteger limit = BigInteger.One << (Math.Min(width, 8) * 8 - (signed ? 1 : 0));
            if (number < (signed ? -limit : BigInteger.Zero) || number >= limit) throw StringPackError("integer overflow");
            if (number < 0) number += BigInteger.One << (width * 8);
            var raw = number.ToByteArray(isUnsigned: true);
            Array.Resize(ref raw, width);
            if (big) Array.Reverse(raw);
            return raw;
        }
        foreach (var field in ParsePackFormat(format))
        {
            var kind = field.Kind;
            int width = field.Width;
            Advance((field.Alignment - pos % field.Alignment) % field.Alignment);
            if (kind is 'x' or 'X') { Advance(width); continue; }
            if (mode == 's')
            {
                if (kind is 'z' or 's') throw StringPackError("variable-length format");
                Advance(width);
                continue;
            }
            if (kind is 'c' or 's' or 'z')
            {
                if (mode == 'p')
                {
                    var value = PackStringArgument(args, arg++, true);
                    if (kind == 'c' && value.Length > width) throw StringPackError("string exceeds fixed width");
                    if (kind == 'z' && value.Contains('\0')) throw StringPackError("zero byte in zero-terminated string");
                    if (kind == 's') Write(EncodeInteger(value.Length, width, false, field.BigEndian));
                    Write(Encoding.Latin1.GetBytes(value));
                    if (kind == 'c') Advance(width - value.Length);
                    if (kind == 'z') Advance(1);
                }
                else
                {
                    int size = width;
                    if (kind == 's')
                    {
                        var length = new BigInteger(Read(width), isUnsigned: true, isBigEndian: field.BigEndian);
                        if (length > bytes.Length - pos) throw StringPackError("length exceeds remaining data");
                        size = (int)length;
                    }
                    if (kind == 'z')
                    {
                        var end = Array.IndexOf(bytes, (byte)0, pos);
                        if (end < 0) throw StringPackError("unterminated string");
                        size = end - pos;
                    }
                    result.Add(DynValue.NewString(Encoding.Latin1.GetString(Read(size))));
                    if (kind == 'z') Advance(1);
                }
                continue;
            }
            if (kind is 'f' or 'd' or 'n')
            {
                if (mode == 'p')
                {
                    var number = PackNumberArgument(args, arg++);
                    var raw = kind == 'f' ? BitConverter.GetBytes((float)number) : BitConverter.GetBytes(number);
                    if (field.BigEndian == BitConverter.IsLittleEndian) Array.Reverse(raw);
                    Write(raw);
                }
                else
                {
                    var raw = Read(width);
                    if (field.BigEndian == BitConverter.IsLittleEndian) Array.Reverse(raw);
                    result.Add(DynValue.NewNumber(kind == 'f' ? BitConverter.ToSingle(raw) : BitConverter.ToDouble(raw)));
                }
                continue;
            }
            bool signed = kind is 'b' or 'h' or 'l' or 'j' or 'i';
            if (mode == 'p')
            {
                var number = PackNumberArgument(args, arg++);
                if (!double.IsFinite(number) || number != Math.Truncate(number)) throw StringPackError("expected integer");
                Write(EncodeInteger(new BigInteger(number), width, signed, field.BigEndian));
            }
            else
            {
                var number = new BigInteger(Read(width), isUnsigned: !signed, isBigEndian: field.BigEndian);
                if (signed)
                {
                    if (number < long.MinValue || number > long.MaxValue) throw StringPackError("integer does not fit in signed 64 bits");
                    result.Add(DynValue.NewNumber((double)(long)number));
                }
                else
                {
                    if (number < 0 || number > ulong.MaxValue) throw StringPackError("integer does not fit in unsigned 64 bits");
                    result.Add(DynValue.NewNumber((double)(ulong)number));
                }
            }
        }
        if (mode == 'p') return DynValue.NewString(Encoding.Latin1.GetString(output.ToArray()));
        if (mode == 's') return DynValue.NewNumber(pos);
        result.Add(DynValue.NewNumber(pos + 1));
        return result.Count == 1 ? result[0] : DynValue.NewTuple(result.ToArray());
    }
}

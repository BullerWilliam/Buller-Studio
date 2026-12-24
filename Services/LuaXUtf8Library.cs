using System.Text;
using System.Globalization;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private sealed class Utf8Text
    {
        public readonly List<int> Positions = [];
        public readonly List<int> Scalars = [];
        public readonly int ByteLength;

        public Utf8Text(string source)
        {
            int position = 1;
            for (int i = 0; i < source.Length; i++)
            {
                var ch = source[i];
                int scalar = ch;
                if (char.IsHighSurrogate(ch) && i + 1 < source.Length && char.IsLowSurrogate(source[i + 1]))
                    scalar = char.ConvertToUtf32(ch, source[++i]);
                else if (char.IsSurrogate(ch))
                    scalar = -1;
                Positions.Add(position);
                Scalars.Add(scalar);
                position = checked(position + (scalar < 0 ? 3 : scalar < 0x80 ? 1 : scalar < 0x800 ? 2 : scalar < 0x10000 ? 3 : 4));
            }
            ByteLength = position - 1;
            Positions.Add(position);
        }

        public int Find(int position) => Positions.BinarySearch(position);
    }

    private static string Utf8String(CallbackArguments args, int index, string method)
    {
        if (index < args.Count && args[index].Type is (DataType.String or DataType.Number) && args[index].CastToString() is { } source)
            return source;
        throw new ScriptRuntimeException($"utf8.{method} expects a string.");
    }

    private static int Utf8Integer(CallbackArguments args, int index, string method, int? fallback = null)
    {
        if ((args.Count <= index || args[index].IsNil()) && fallback.HasValue) return fallback.Value;
        double number = Math.Truncate(args.Count > index ? args[index].CastToNumber() ?? double.NaN : double.NaN);
        if (double.IsFinite(number) && number >= int.MinValue && number <= int.MaxValue)
            return (int)number;
        throw new ScriptRuntimeException($"utf8.{method} expects an integer at argument {index + 1}.");
    }

    private static int Utf8Relative(int value, int length) =>
        value < 0 ? (int)Math.Max(0L, (long)length + value + 1) : value;

    private void InstallLuauUtf8()
    {
        var utf8 = new Table(script);
        utf8.Set("char", DynValue.NewCallback((_, args) =>
        {
            var result = new StringBuilder();
            for (int i = 0; i < args.Count; i++)
            {
                int scalar = Utf8Integer(args, i, "char");
                if (!Rune.IsValid(scalar)) throw new ScriptRuntimeException("utf8.char expects a Unicode scalar.");
                result.Append(char.ConvertFromUtf32(scalar));
            }
            return DynValue.NewString(result.ToString());
        }));
        utf8.Set("len", DynValue.NewCallback((_, args) =>
        {
            var text = new Utf8Text(Utf8String(args, 0, "len"));
            int start = Utf8Relative(Utf8Integer(args, 1, "len", 1), text.ByteLength);
            int end = Utf8Relative(Utf8Integer(args, 2, "len", -1), text.ByteLength);
            if (start < 1 || start > text.ByteLength + 1 || end > text.ByteLength)
                throw new ScriptRuntimeException("utf8.len index out of bounds.");
            if (start > end) return DynValue.NewNumber(0);
            int index = text.Find(start);
            if (index < 0) return DynValue.NewTuple(DynValue.Nil, DynValue.NewNumber(start));
            int count = 0;
            while (index < text.Scalars.Count && text.Positions[index] <= end)
            {
                if (text.Scalars[index] < 0)
                    return DynValue.NewTuple(DynValue.Nil, DynValue.NewNumber(text.Positions[index]));
                index++;
                count++;
            }
            return DynValue.NewNumber(count);
        }));
        utf8.Set("codepoint", DynValue.NewCallback((_, args) =>
        {
            var text = new Utf8Text(Utf8String(args, 0, "codepoint"));
            int rawStart = Utf8Integer(args, 1, "codepoint", 1);
            int start = Utf8Relative(rawStart, text.ByteLength);
            int end = Utf8Relative(Utf8Integer(args, 2, "codepoint", rawStart), text.ByteLength);
            if (start < 1 || end > text.ByteLength)
                throw new ScriptRuntimeException("utf8.codepoint index out of bounds.");
            if (start > end) return DynValue.Void;
            int index = text.Find(start);
            if (index < 0) throw new ScriptRuntimeException("Invalid UTF-8 codepoint start.");
            var values = new List<DynValue>();
            while (index < text.Scalars.Count && text.Positions[index] <= end)
            {
                int scalar = text.Scalars[index++];
                if (scalar < 0) throw new ScriptRuntimeException("Invalid Unicode scalar.");
                values.Add(DynValue.NewNumber(scalar));
            }
            return values.Count == 0 ? DynValue.Void : values.Count == 1 ? values[0] : DynValue.NewTuple(values.ToArray());
        }));
        utf8.Set("offset", DynValue.NewCallback((_, args) =>
        {
            var text = new Utf8Text(Utf8String(args, 0, "offset"));
            int n = Utf8Integer(args, 1, "offset");
            int position = Utf8Relative(Utf8Integer(args, 2, "offset", n >= 0 ? 1 : text.ByteLength + 1), text.ByteLength);
            if (position < 1 || position > text.ByteLength + 1)
                throw new ScriptRuntimeException("utf8.offset index out of bounds.");
            if (text.Scalars.Contains(-1)) throw new ScriptRuntimeException("Invalid Unicode scalar.");
            int index = text.Find(position);
            if (n == 0) return DynValue.NewNumber(text.Positions[index >= 0 ? index : ~index - 1]);
            if (index < 0) throw new ScriptRuntimeException("utf8.offset initial position is a continuation byte.");
            long target = (long)index + (n > 0 ? n - 1L : n);
            return target >= 0 && target < text.Positions.Count
                ? DynValue.NewNumber(text.Positions[(int)target]) : DynValue.Nil;
        }));
        utf8.Set("codes", DynValue.NewCallback((_, args) =>
        {
            string source = Utf8String(args, 0, "codes");
            var parsed = new Utf8Text(source);
            var iterator = DynValue.NewCallback((_, iteration) =>
            {
                string state = Utf8String(iteration, 0, "codes");
                var text = state == source ? parsed : new Utf8Text(state);
                double converted = Math.Truncate(iteration.Count < 2 ? 0 : iteration[1].CastToNumber() ?? 0);
                if (!double.IsFinite(converted) || converted < int.MinValue || converted > int.MaxValue)
                    throw new ScriptRuntimeException("utf8.codes iterator position out of bounds.");
                int control = (int)converted;
                if (control >= text.ByteLength && control > 0) return DynValue.Void;
                int index = 0;
                if (control > 0)
                {
                    int current = text.Find(control);
                    index = current >= 0 ? current + 1 : ~current;
                }
                if (index >= text.Scalars.Count) return DynValue.Void;
                int scalar = text.Scalars[index];
                if (scalar < 0) throw new ScriptRuntimeException("Invalid Unicode scalar.");
                return DynValue.NewTuple(DynValue.NewNumber(text.Positions[index]), DynValue.NewNumber(scalar));
            });
            return DynValue.NewTuple(iterator, DynValue.NewString(source), DynValue.NewNumber(0));
        }));
        foreach (var (name, form) in new[] { ("nfcnormalize", NormalizationForm.FormC), ("nfdnormalize", NormalizationForm.FormD) })
        {
            utf8.Set(name, DynValue.NewCallback((_, args) =>
            {
                string source = Utf8String(args, 0, name);
                if (source.Length > 1_000_000) throw new ScriptRuntimeException($"utf8.{name} input exceeds local text limit.");
                if (new Utf8Text(source).Scalars.Contains(-1)) throw new ScriptRuntimeException("Invalid Unicode scalar.");
                try { return DynValue.NewString(source.Normalize(form)); }
                catch (ArgumentException) { throw new ScriptRuntimeException("Invalid Unicode normalization input."); }
            }));
        }
        utf8.Set("graphemes", DynValue.NewCallback((_, args) =>
        {
            string source = Utf8String(args, 0, "graphemes");
            if (source.Length > 1_000_000) throw new ScriptRuntimeException("utf8.graphemes input exceeds local text limit.");
            var text = new Utf8Text(source);
            if (text.Scalars.Contains(-1)) throw new ScriptRuntimeException("Invalid Unicode scalar.");
            int first = Utf8Relative(Utf8Integer(args, 1, "graphemes", 1), text.ByteLength);
            int last = Utf8Relative(Utf8Integer(args, 2, "graphemes", -1), text.ByteLength);
            if (first < 1 || first > text.ByteLength + 1 || last > text.ByteLength)
                throw new ScriptRuntimeException("utf8.graphemes range out of bounds.");
            if (first > last) return DynValue.NewCallback((_, _) => DynValue.Void);
            int firstScalar = text.Find(first), endScalar = text.Find(last + 1);
            if (firstScalar < 0 || endScalar < 0)
                throw new ScriptRuntimeException("utf8.graphemes range must contain complete UTF-8 codepoints.");
            int firstChar = 0, endChar = 0;
            for (int i = 0; i < endScalar; i++)
            {
                int characters = text.Scalars[i] >= 0x10000 ? 2 : 1;
                if (i < firstScalar) firstChar += characters;
                endChar += characters;
            }
            var iterator = StringInfo.GetTextElementEnumerator(source.Substring(firstChar, endChar - firstChar));
            int nextByte = first;
            return DynValue.NewCallback((_, _) =>
            {
                if (!iterator.MoveNext()) return DynValue.Void;
                int length = Encoding.UTF8.GetByteCount(iterator.GetTextElement());
                int start = nextByte;
                nextByte += length;
                return DynValue.NewTuple(DynValue.NewNumber(start), DynValue.NewNumber(nextByte - 1));
            });
        }));
        script.Globals.Set("utf8", DynValue.NewTable(utf8));
    }
}

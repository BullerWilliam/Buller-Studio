using System.IO;
using System.Text;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private static readonly byte[] LocalSerializationMagic = "BSV1"u8.ToArray();
    private static readonly UTF8Encoding LocalSerializationText = new(false, true);
    private const int LocalSerializationDepth = 100;
    private const int LocalSerializationEntries = 250000;

    private Table CreateLocalSerializationService()
    {
        var service = new Table(script);
        runtimeTypeTags.Add(service, new LuaXTypeTag("SerializationService"));
        service.Set("Name", DynValue.NewString("SerializationService"));
        service.Set("ClassName", DynValue.NewString("SerializationService"));
        service.Set("IsA", DynValue.NewCallback((_, args) =>
        {
            var i = GetServiceMethodArgumentIndex(service, args);
            return DynValue.NewBoolean(args.Count == i + 1 && args[i].Type == DataType.String &&
                args[i].String is "Object" or "Instance" or "SerializationService");
        }));
        service.Set("SerializeValue", DynValue.NewCallback((_, args) =>
        {
            var i = GetServiceMethodArgumentIndex(service, args);
            ValidateLocalSerializationArgs(args, i);
            try
            {
                using var output = new MemoryStream();
                using var writer = new BinaryWriter(output, LocalSerializationText, true);
                writer.Write(LocalSerializationMagic);
                var entries = 0;
                WriteLocalSerializedValue(writer, args[i], new HashSet<Table>(ReferenceEqualityComparer.Instance), ref entries, 0);
                return NewBuffer(output.ToArray());
            }
            catch (EncoderFallbackException) { throw new ScriptRuntimeException("Invalid local serialized text."); }
        }));
        service.Set("DeserializeValue", DynValue.NewCallback((_, args) =>
        {
            var i = GetServiceMethodArgumentIndex(service, args);
            ValidateLocalSerializationArgs(args, i);
            try
            {
                using var input = new MemoryStream(ReadBuffer(args[i]), false);
                using var reader = new BinaryReader(input, LocalSerializationText, true);
                if (!reader.ReadBytes(4).SequenceEqual(LocalSerializationMagic))
                    throw new ScriptRuntimeException("Expected a local BSV1 serialization buffer.");
                var entries = 0;
                var value = ReadLocalSerializedValue(reader, ref entries, 0);
                if (input.Position != input.Length) throw new ScriptRuntimeException("Trailing local serialization bytes.");
                return value;
            }
            catch (EndOfStreamException) { throw new ScriptRuntimeException("Truncated local serialization data."); }
            catch (DecoderFallbackException) { throw new ScriptRuntimeException("Invalid local serialized text."); }
        }));
        service.ReadOnly = true;
        return service;
    }

    private static void ValidateLocalSerializationArgs(CallbackArguments args, int i)
    {
        if (args.Count < i + 1 || args.Count > i + 2 ||
            (args.Count == i + 2 && !args[i + 1].IsNil() &&
                (args[i + 1].Type != DataType.String || args[i + 1].String != "Binary")))
            throw new ScriptRuntimeException("Local SerializationService expects a value and optional Binary format.");
    }

    private void InstallLocalSerializationEnum(Table enums)
    {
        var format = new Table(script);
        format.Set("Binary", DynValue.NewString("Binary"));
        format.ReadOnly = true;
        enums.Set("SerializationFormat", DynValue.NewTable(format));
    }

    private static void ReserveLocalSerialization(BinaryWriter writer, int bytes)
    {
        if (bytes < 0 || bytes > LocalBufferLimit - writer.BaseStream.Length)
            throw new ScriptRuntimeException("Local serialized buffer exceeds 1 MiB.");
    }

    private static void WriteLocalSerializationText(BinaryWriter writer, string value)
    {
        var length = LocalSerializationText.GetByteCount(value);
        ReserveLocalSerialization(writer, 4);
        writer.Write(length);
        ReserveLocalSerialization(writer, length);
        writer.Write(LocalSerializationText.GetBytes(value));
    }

    private void WriteLocalSerializedValue(BinaryWriter writer, DynValue value, HashSet<Table> ancestors, ref int entries, int depth)
    {
        if (depth > LocalSerializationDepth) throw new ScriptRuntimeException("Local serialization nesting exceeds 100.");
        ReserveLocalSerialization(writer, 1);
        switch (value.Type)
        {
            case DataType.Boolean:
                writer.Write((byte)(value.Boolean ? 1 : 0));
                break;
            case DataType.Number when double.IsFinite(value.Number):
                writer.Write((byte)2);
                ReserveLocalSerialization(writer, 8);
                writer.Write(value.Number);
                break;
            case DataType.String:
                writer.Write((byte)3);
                WriteLocalSerializationText(writer, value.String);
                break;
            case DataType.Table when IsLocalBuffer(value):
                writer.Write((byte)4);
                var buffer = ReadBuffer(value);
                ReserveLocalSerialization(writer, 4);
                writer.Write(buffer.Length);
                ReserveLocalSerialization(writer, buffer.Length);
                writer.Write(buffer);
                break;
            case DataType.Table when !runtimeTypeTags.TryGetValue(value.Table, out _):
                if (!ancestors.Add(value.Table)) throw new ScriptRuntimeException("Local serialization does not support cycles.");
                try
                {
                    var pairs = value.Table.Pairs.Take(LocalSerializationEntries - entries + 1).ToArray();
                    if (pairs.Length > LocalSerializationEntries - entries)
                        throw new ScriptRuntimeException("Too many local serialization table entries.");
                    entries += pairs.Length;
                    writer.Write((byte)5);
                    ReserveLocalSerialization(writer, 4);
                    writer.Write(pairs.Length);
                    foreach (var pair in pairs)
                    {
                        if (pair.Key.Type != DataType.String &&
                            (pair.Key.Type != DataType.Number || !double.IsFinite(pair.Key.Number)))
                            throw new ScriptRuntimeException("Local serialization requires string or finite number table keys.");
                        WriteLocalSerializedValue(writer, pair.Key, ancestors, ref entries, depth + 1);
                        WriteLocalSerializedValue(writer, pair.Value, ancestors, ref entries, depth + 1);
                    }
                }
                finally { ancestors.Remove(value.Table); }
                break;
            default:
                throw new ScriptRuntimeException("Unsupported local serialization value.");
        }
    }

    private static byte[] ReadLocalSerializedBytes(BinaryReader reader)
    {
        var length = reader.ReadInt32();
        if (length < 0 || length > LocalBufferLimit || length > reader.BaseStream.Length - reader.BaseStream.Position)
            throw new ScriptRuntimeException("Invalid local serialization length.");
        return reader.ReadBytes(length);
    }

    private DynValue ReadLocalSerializedValue(BinaryReader reader, ref int entries, int depth)
    {
        if (depth > LocalSerializationDepth) throw new ScriptRuntimeException("Local serialization nesting exceeds 100.");
        switch (reader.ReadByte())
        {
            case 0: return DynValue.False;
            case 1: return DynValue.True;
            case 2:
                var number = reader.ReadDouble();
                if (!double.IsFinite(number)) throw new ScriptRuntimeException("Invalid local serialization number.");
                return DynValue.NewNumber(number);
            case 3: return DynValue.NewString(LocalSerializationText.GetString(ReadLocalSerializedBytes(reader)));
            case 4: return NewBuffer(ReadLocalSerializedBytes(reader));
            case 5:
                var count = reader.ReadInt32();
                if (count < 0 || count > LocalSerializationEntries - entries ||
                    count > (reader.BaseStream.Length - reader.BaseStream.Position) / 2)
                    throw new ScriptRuntimeException("Invalid local serialization table count.");
                entries += count;
                var table = new Table(script);
                for (var n = 0; n < count; n++)
                {
                    var key = ReadLocalSerializedValue(reader, ref entries, depth + 1);
                    if (key.Type is not (DataType.String or DataType.Number) || !table.Get(key).IsNil())
                        throw new ScriptRuntimeException("Invalid or duplicate local serialization table key.");
                    table.Set(key, ReadLocalSerializedValue(reader, ref entries, depth + 1));
                }
                return DynValue.NewTable(table);
            default: throw new ScriptRuntimeException("Unknown local serialization tag.");
        }
    }
}

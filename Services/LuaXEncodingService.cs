using System.Buffers.Binary;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private const int LocalBufferLimit = 1024 * 1024;
    private readonly ConditionalWeakTable<Table, byte[]> bufferStorage = new();

    private DynValue NewBuffer(byte[] bytes)
    {
        if (bytes.Length > LocalBufferLimit) throw new ScriptRuntimeException("Local buffer size exceeds 1 MiB.");
        var handle = new Table(script);
        runtimeTypeTags.Add(handle, new LuaXTypeTag("buffer"));
        bufferStorage.Add(handle, bytes);
        handle.ReadOnly = true;
        return DynValue.NewTable(handle);
    }

    private bool IsLocalBuffer(DynValue value) =>
        value.Type == DataType.Table && bufferStorage.TryGetValue(value.Table, out _);

    private byte[] ReadBuffer(DynValue value)
    {
        if (value.Type != DataType.Table || !bufferStorage.TryGetValue(value.Table, out var bytes))
            throw new ScriptRuntimeException("Expected a buffer.");
        return bytes;
    }

    private static byte[] ReadByteString(DynValue value)
    {
        if (value.Type != DataType.String || value.String.Length > LocalBufferLimit || value.String.Any(character => character > 255))
            throw new ScriptRuntimeException("Expected a byte string of at most 1 MiB.");
        return Encoding.Latin1.GetBytes(value.String);
    }

    private static int BufferInteger(DynValue value, int minimum, int maximum)
    {
        if (value.Type != DataType.Number || !double.IsFinite(value.Number) || value.Number < minimum
            || value.Number > maximum || value.Number != Math.Truncate(value.Number))
            throw new ScriptRuntimeException("Buffer integer or bounds are invalid.");
        return (int)value.Number;
    }

    private static double BufferNumber(DynValue value)
    {
        if (value.Type is not (DataType.Number or DataType.String) || value.CastToNumber() is not { } number)
            throw new ScriptRuntimeException("Expected a numeric buffer value.");
        return number;
    }

    private static int LuauBufferInteger(DynValue value, int minimum, int maximum) =>
        BufferInteger(DynValue.NewNumber(BufferNumber(value)), minimum, maximum);

    private static byte[] ReadLuauBufferString(DynValue value)
    {
        if (value.Type is not (DataType.String or DataType.Number) || value.CastToString() is not { } text)
            throw new ScriptRuntimeException("Expected a byte string.");
        return ReadByteString(DynValue.NewString(text));
    }

    private static void RequireLuauBufferArity(CallbackArguments args, int minimum)
    {
        if (args.Count < minimum) throw new ScriptRuntimeException("Invalid number of arguments.");
    }

    private static uint BufferBits(DynValue value)
    {
        var number = BufferNumber(value);
        if (!double.IsFinite(number)) throw new ScriptRuntimeException("Expected a finite integer buffer value.");
        const double modulus = 4294967296;
        var wrapped = Math.Truncate(number) % modulus;
        return (uint)(wrapped < 0 ? wrapped + modulus : wrapped);
    }

    private static void RequireArity(CallbackArguments args, int expected)
    {
        if (args.Count != expected) throw new ScriptRuntimeException("Invalid number of arguments.");
    }

    private void InstallLuauBuffer()
    {
        var library = new Table(script);
        library.Set("create", DynValue.NewCallback((_, args) =>
        {
            RequireLuauBufferArity(args, 1);
            return NewBuffer(new byte[LuauBufferInteger(args[0], 0, LocalBufferLimit)]);
        }));
        library.Set("fromstring", DynValue.NewCallback((_, args) =>
        {
            RequireLuauBufferArity(args, 1);
            return NewBuffer(ReadLuauBufferString(args[0]));
        }));
        library.Set("tostring", DynValue.NewCallback((_, args) =>
        {
            RequireLuauBufferArity(args, 1);
            return DynValue.NewString(Encoding.Latin1.GetString(ReadBuffer(args[0])));
        }));
        library.Set("len", DynValue.NewCallback((_, args) =>
        {
            RequireLuauBufferArity(args, 1);
            return DynValue.NewNumber(ReadBuffer(args[0]).Length);
        }));
        void RegisterNumeric(string suffix, int width, Func<byte[], int, double> read, Action<byte[], int, DynValue> write)
        {
            library.Set("read" + suffix, DynValue.NewCallback((_, args) =>
            {
                RequireLuauBufferArity(args, 2);
                var bytes = ReadBuffer(args[0]);
                var offset = LuauBufferInteger(args[1], 0, bytes.Length - width);
                return DynValue.NewNumber(read(bytes, offset));
            }));
            library.Set("write" + suffix, DynValue.NewCallback((_, args) =>
            {
                RequireLuauBufferArity(args, 3);
                var bytes = ReadBuffer(args[0]);
                var offset = LuauBufferInteger(args[1], 0, bytes.Length - width);
                write(bytes, offset, args[2]);
                return DynValue.Void;
            }));
        }
        RegisterNumeric("i8", 1, (b, i) => unchecked((sbyte)b[i]), (b, i, v) => b[i] = unchecked((byte)BufferBits(v)));
        RegisterNumeric("u8", 1, (b, i) => b[i], (b, i, v) => b[i] = unchecked((byte)BufferBits(v)));
        RegisterNumeric("i16", 2, (b, i) => BinaryPrimitives.ReadInt16LittleEndian(b.AsSpan(i)),
            (b, i, v) => BinaryPrimitives.WriteUInt16LittleEndian(b.AsSpan(i), unchecked((ushort)BufferBits(v))));
        RegisterNumeric("u16", 2, (b, i) => BinaryPrimitives.ReadUInt16LittleEndian(b.AsSpan(i)),
            (b, i, v) => BinaryPrimitives.WriteUInt16LittleEndian(b.AsSpan(i), unchecked((ushort)BufferBits(v))));
        RegisterNumeric("i32", 4, (b, i) => BinaryPrimitives.ReadInt32LittleEndian(b.AsSpan(i)),
            (b, i, v) => BinaryPrimitives.WriteUInt32LittleEndian(b.AsSpan(i), BufferBits(v)));
        RegisterNumeric("u32", 4, (b, i) => BinaryPrimitives.ReadUInt32LittleEndian(b.AsSpan(i)),
            (b, i, v) => BinaryPrimitives.WriteUInt32LittleEndian(b.AsSpan(i), BufferBits(v)));
        RegisterNumeric("f32", 4, (b, i) => BinaryPrimitives.ReadSingleLittleEndian(b.AsSpan(i)),
            (b, i, v) => BinaryPrimitives.WriteSingleLittleEndian(b.AsSpan(i), (float)BufferNumber(v)));
        RegisterNumeric("f64", 8, (b, i) => BinaryPrimitives.ReadDoubleLittleEndian(b.AsSpan(i)),
            (b, i, v) => BinaryPrimitives.WriteDoubleLittleEndian(b.AsSpan(i), BufferNumber(v)));

        library.Set("readbits", DynValue.NewCallback((_, args) =>
        {
            RequireLuauBufferArity(args, 3);
            var bytes = ReadBuffer(args[0]);
            var offset = LuauBufferInteger(args[1], 0, bytes.Length * 8);
            var count = LuauBufferInteger(args[2], 0, 32);
            if (count > bytes.Length * 8 - offset) throw new ScriptRuntimeException("Buffer bit range exceeds bounds.");
            uint value = 0;
            for (int i = 0; i < count; i++)
            {
                int bit = offset + i;
                value |= (uint)((bytes[bit / 8] >> (bit % 8)) & 1) << i;
            }
            return DynValue.NewNumber(value);
        }));
        library.Set("writebits", DynValue.NewCallback((_, args) =>
        {
            RequireLuauBufferArity(args, 4);
            var bytes = ReadBuffer(args[0]);
            var offset = LuauBufferInteger(args[1], 0, bytes.Length * 8);
            var count = LuauBufferInteger(args[2], 0, 32);
            if (count > bytes.Length * 8 - offset) throw new ScriptRuntimeException("Buffer bit range exceeds bounds.");
            uint value = BufferBits(args[3]);
            for (int i = 0; i < count; i++)
            {
                int bit = offset + i;
                int mask = 1 << (bit % 8);
                bytes[bit / 8] = (byte)((bytes[bit / 8] & ~mask) | (((value >> i) & 1) != 0 ? mask : 0));
            }
            return DynValue.Void;
        }));
        library.Set("copy", DynValue.NewCallback((_, args) =>
        {
            RequireLuauBufferArity(args, 3);
            var target = ReadBuffer(args[0]);
            var targetOffset = LuauBufferInteger(args[1], 0, target.Length);
            var source = ReadBuffer(args[2]);
            int sourceOffset = args.Count < 4 || args[3].IsNil() ? 0 : LuauBufferInteger(args[3], 0, source.Length);
            int count = args.Count < 5 || args[4].IsNil() ? source.Length - sourceOffset : LuauBufferInteger(args[4], 0, source.Length - sourceOffset);
            if (count > target.Length - targetOffset) throw new ScriptRuntimeException("Buffer copy exceeds target bounds.");
            Array.Copy(source, sourceOffset, target, targetOffset, count);
            return DynValue.Void;
        }));
        library.Set("fill", DynValue.NewCallback((_, args) =>
        {
            RequireLuauBufferArity(args, 3);
            var bytes = ReadBuffer(args[0]);
            var offset = LuauBufferInteger(args[1], 0, bytes.Length);
            var value = unchecked((byte)BufferBits(args[2]));
            var count = args.Count < 4 || args[3].IsNil() ? bytes.Length - offset : LuauBufferInteger(args[3], 0, bytes.Length - offset);
            Array.Fill(bytes, value, offset, count);
            return DynValue.Void;
        }));
        library.Set("readstring", DynValue.NewCallback((_, args) =>
        {
            RequireLuauBufferArity(args, 3);
            var bytes = ReadBuffer(args[0]);
            var offset = LuauBufferInteger(args[1], 0, bytes.Length);
            var count = LuauBufferInteger(args[2], 0, bytes.Length - offset);
            return DynValue.NewString(Encoding.Latin1.GetString(bytes, offset, count));
        }));
        library.Set("writestring", DynValue.NewCallback((_, args) =>
        {
            RequireLuauBufferArity(args, 3);
            var bytes = ReadBuffer(args[0]);
            var offset = LuauBufferInteger(args[1], 0, bytes.Length);
            var source = ReadLuauBufferString(args[2]);
            var count = args.Count < 4 || args[3].IsNil() ? source.Length : LuauBufferInteger(args[3], 0, source.Length);
            if (count > bytes.Length - offset) throw new ScriptRuntimeException("Buffer string exceeds bounds.");
            Array.Copy(source, 0, bytes, offset, count);
            return DynValue.Void;
        }));
        InstallBufferVectors(library);
        script.Globals.Set("buffer", DynValue.NewTable(library));
    }

    private static byte[] ComputeLocalHash(byte[] bytes, DynValue algorithm)
    {
        if (algorithm.Type != DataType.String) throw new ScriptRuntimeException("Expected a supported HashAlgorithm.");
        return algorithm.String switch
        {
            "Md5" => MD5.HashData(bytes),
            "Sha1" => SHA1.HashData(bytes),
            "Sha256" => SHA256.HashData(bytes),
            _ => throw new ScriptRuntimeException("Unsupported local HashAlgorithm.")
        };
    }

    private Table CreateEncodingService()
    {
        var service = new Table(script);
        runtimeTypeTags.Add(service, new LuaXTypeTag("EncodingService"));
        service.Set("Name", DynValue.NewString("EncodingService"));
        service.Set("ClassName", DynValue.NewString("EncodingService"));
        service.Set("IsA", DynValue.NewCallback((_, args) =>
        {
            var index = GetServiceMethodArgumentIndex(service, args);
            return DynValue.NewBoolean(args.Count == index + 1 && args[index].Type == DataType.String
                && args[index].String is "Instance" or "EncodingService");
        }));
        service.Set("Base64Encode", DynValue.NewCallback((_, args) =>
        {
            var index = GetServiceMethodArgumentIndex(service, args);
            RequireArity(args, index + 1);
            return NewBuffer(Encoding.ASCII.GetBytes(Convert.ToBase64String(ReadBuffer(args[index]))));
        }));
        service.Set("Base64Decode", DynValue.NewCallback((_, args) =>
        {
            var index = GetServiceMethodArgumentIndex(service, args);
            RequireArity(args, index + 1);
            try
            {
                return NewBuffer(Convert.FromBase64String(Encoding.Latin1.GetString(ReadBuffer(args[index]))));
            }
            catch (FormatException) { throw new ScriptRuntimeException("Invalid Base64 data."); }
        }));
        service.Set("ComputeBufferHash", DynValue.NewCallback((_, args) =>
        {
            var index = GetServiceMethodArgumentIndex(service, args);
            RequireArity(args, index + 2);
            return NewBuffer(ComputeLocalHash(ReadBuffer(args[index]), args[index + 1]));
        }));
        service.Set("ComputeStringHash", DynValue.NewCallback((_, args) =>
        {
            var index = GetServiceMethodArgumentIndex(service, args);
            RequireArity(args, index + 2);
            return DynValue.NewString(Encoding.Latin1.GetString(ComputeLocalHash(ReadByteString(args[index]), args[index + 1])));
        }));
        InstallLocalZstdMethods(service);
        return service;
    }
}

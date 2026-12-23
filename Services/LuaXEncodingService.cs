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

    private static void RequireArity(CallbackArguments args, int expected)
    {
        if (args.Count != expected) throw new ScriptRuntimeException("Invalid number of arguments.");
    }

    private void InstallLuauBuffer()
    {
        var library = new Table(script);
        library.Set("create", DynValue.NewCallback((_, args) =>
        {
            RequireArity(args, 1);
            return NewBuffer(new byte[BufferInteger(args[0], 0, LocalBufferLimit)]);
        }));
        library.Set("fromstring", DynValue.NewCallback((_, args) =>
        {
            RequireArity(args, 1);
            return NewBuffer(ReadByteString(args[0]));
        }));
        library.Set("tostring", DynValue.NewCallback((_, args) =>
        {
            RequireArity(args, 1);
            return DynValue.NewString(Encoding.Latin1.GetString(ReadBuffer(args[0])));
        }));
        library.Set("len", DynValue.NewCallback((_, args) =>
        {
            RequireArity(args, 1);
            return DynValue.NewNumber(ReadBuffer(args[0]).Length);
        }));
        library.Set("readu8", DynValue.NewCallback((_, args) =>
        {
            RequireArity(args, 2);
            var bytes = ReadBuffer(args[0]);
            return DynValue.NewNumber(bytes[BufferInteger(args[1], 0, bytes.Length - 1)]);
        }));
        library.Set("writeu8", DynValue.NewCallback((_, args) =>
        {
            RequireArity(args, 3);
            var bytes = ReadBuffer(args[0]);
            var position = BufferInteger(args[1], 0, bytes.Length - 1);
            bytes[position] = (byte)BufferInteger(args[2], 0, 255);
            return DynValue.Nil;
        }));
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
        return service;
    }
}

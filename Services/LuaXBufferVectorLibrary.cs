using System.Buffers.Binary;
using System.Numerics;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private void InstallBufferVectors(Table library)
    {
        foreach (var components in new[] { 2, 3 })
        {
            var width = components * sizeof(float);
            var name = $"vectorf32x{components}";
            library.Set("read" + name, DynValue.NewCallback((_, args) =>
            {
                RequireLuauBufferArity(args, 2);
                var bytes = ReadBuffer(args[0]);
                var offset = LuauBufferInteger(args[1], 0, bytes.Length - width);
                var data = bytes.AsSpan(offset, width);
                float x = BinaryPrimitives.ReadSingleLittleEndian(data);
                float y = BinaryPrimitives.ReadSingleLittleEndian(data[sizeof(float)..]);
                float z = components == 3 ? BinaryPrimitives.ReadSingleLittleEndian(data[(2 * sizeof(float))..]) : 0;
                return LocalVectorValue(new Vector3(x, y, z));
            }));
            library.Set("write" + name, DynValue.NewCallback((_, args) =>
            {
                RequireLuauBufferArity(args, 3);
                var bytes = ReadBuffer(args[0]);
                var offset = LuauBufferInteger(args[1], 0, bytes.Length - width);
                if (!TryGetLocalVector(args[2], out var vector))
                    throw new ScriptRuntimeException("Expected a local vector.");
                var data = bytes.AsSpan(offset, width);
                BinaryPrimitives.WriteSingleLittleEndian(data, vector.X);
                BinaryPrimitives.WriteSingleLittleEndian(data[sizeof(float)..], vector.Y);
                if (components == 3)
                    BinaryPrimitives.WriteSingleLittleEndian(data[(2 * sizeof(float))..], vector.Z);
                return DynValue.Void;
            }));
        }
    }
}

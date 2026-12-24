using System.IO;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private void InstallLocalCompressionAlgorithm(Table enums)
    {
        var items=new Table(script);
        items.Set("Zstd",DynValue.NewString("Zstd"));
        items.ReadOnly=true;
        enums.Set("CompressionAlgorithm",DynValue.NewTable(items));
    }

    private void InstallLocalZstdMethods(Table service)
    {
        int Validate(CallbackArguments args,bool compress)
        {
            var i=GetServiceMethodArgumentIndex(service,args);
            if(args.Count<i+2||args.Count>i+(compress?3:2)||args[i+1].Type!=DataType.String||args[i+1].String!="Zstd")
                throw new ScriptRuntimeException("Expected a buffer and CompressionAlgorithm.Zstd.");
            return i;
        }
        service.Set("CompressBuffer",DynValue.NewCallback((_,args)=>
        {
            int i=Validate(args,true);
            var input=ReadBuffer(args[i]);
            var level=args.Count==i+3&&!args[i+2].IsNil()?BufferInteger(args[i+2],-7,22):1;
            try{return NewBuffer(LocalZstdRawFrames.Compress(input,level));}
            catch(InvalidDataException ex){throw new ScriptRuntimeException(ex.Message);}
        }));
        service.Set("DecompressBuffer",DynValue.NewCallback((_,args)=>
        {
            int i=Validate(args,false);
            var input=ReadBuffer(args[i]);
            try{return NewBuffer(LocalZstdRawFrames.Decompress(input));}
            catch(InvalidDataException ex){throw new ScriptRuntimeException(ex.Message);}
        }));
        service.Set("GetDecompressedBufferSize",DynValue.NewCallback((_,args)=>
        {
            int i=Validate(args,false);
            return LocalZstdRawFrames.DecompressedSize(ReadBuffer(args[i])) is int size?DynValue.NewNumber(size):DynValue.Nil;
        }));
    }
}

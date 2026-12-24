using System.Buffers.Binary;

namespace BullerStudio.Services;

public static class LocalCanvasGroupTintShader
{
    private static uint Instruction(uint operation,uint count)=>(count<<24)|operation;
    private static uint Register(uint type,uint index=0)=>0x80000000u|((type&7u)<<28)|((type&24u)<<8)|index;
    private static uint Destination(uint type,uint mask)=>Register(type)|(mask<<16);
    private static uint Source(uint type)=>Register(type)|0x00e40000u;

    public static byte[] Bytecode()
    {
        const uint temp=0,constant=2,texture=3,colorOutput=8,sampler=10;
        const uint declaration=31,textureLoad=66,multiply=5,move=1;
        uint[] tokens=
        [
            0xffff0200u,
            Instruction(declaration,2),0x80000000u,Destination(texture,3),
            Instruction(declaration,2),0x90000000u,Destination(sampler,15),
            Instruction(textureLoad,3),Destination(temp,15),Source(texture),Source(sampler),
            Instruction(multiply,3),Destination(temp,7),Source(temp),Source(constant),
            Instruction(move,2),Destination(colorOutput,15),Source(temp),
            0x0000ffffu
        ];
        var bytes=new byte[tokens.Length*4];
        for(int i=0;i<tokens.Length;i++)BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(i*4,4),tokens[i]);
        return bytes;
    }
}

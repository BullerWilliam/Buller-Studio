using System.Buffers.Binary;
using System.IO;

namespace BullerStudio.Services;

internal static class LocalZstdRawFrames
{
    private const uint Magic=0xFD2FB528;
    private const int MaxBlock=128*1024;
    internal const int Limit=1024*1024;

    internal static byte[] Compress(byte[] input,int level)
    {
        if(input.Length>Limit||level is <-7 or >22)throw new InvalidDataException("Local Zstd input or level exceeds bounds.");
        using var output=new MemoryStream();
        Span<byte> header=stackalloc byte[9];
        BinaryPrimitives.WriteUInt32LittleEndian(header,Magic);
        int size=input.Length,headerLength;
        if(size<256){header[4]=0x20;header[5]=(byte)size;headerLength=6;}
        else if(size<=65791)
        {
            header[4]=0x60;BinaryPrimitives.WriteUInt16LittleEndian(header[5..],(ushort)(size-256));headerLength=7;
        }
        else
        {
            header[4]=0xA0;BinaryPrimitives.WriteUInt32LittleEndian(header[5..],(uint)size);headerLength=9;
        }
        output.Write(header[..headerLength]);
        var threshold=level<=0?128:level<=5?16:8;
        void Block(int start,int count,bool rle)
        {
            int length=3+(rle?1:count);
            if(output.Length+length>Limit)throw new InvalidDataException("Compressed Zstd output exceeds the local 1 MiB buffer limit.");
            int descriptor=(count<<3)|(rle?2:0)|(start+count==size?1:0);
            output.WriteByte((byte)descriptor);output.WriteByte((byte)(descriptor>>8));output.WriteByte((byte)(descriptor>>16));
            if(rle)output.WriteByte(input[start]);else output.Write(input,start,count);
        }
        if(size==0)Block(0,0,false);
        for(int chunk=0;chunk<size;)
        {
            int end=Math.Min(chunk+MaxBlock,size);
            int rawStart=chunk,cursor=chunk;
            while(cursor<end)
            {
                int run=cursor+1;
                while(run<end&&input[run]==input[cursor])run++;
                if(run-cursor>=threshold)
                {
                    if(cursor>rawStart)Block(rawStart,cursor-rawStart,false);
                    Block(cursor,run-cursor,true);
                    rawStart=run;
                }
                cursor=run;
            }
            if(rawStart<end)Block(rawStart,end-rawStart,false);
            chunk=end;
        }
        return output.ToArray();
    }

    private static bool Header(byte[] input,out int cursor,out int size)
    {
        cursor=0;size=0;
        if(input.Length<6||input.Length>Limit||BinaryPrimitives.ReadUInt32LittleEndian(input)!=Magic)return false;
        int descriptor=input[4];
        if((descriptor&0x3F)!=0x20)return false;
        int length=(descriptor>>6) switch {0=>1,1=>2,2=>4,_=>8};
        cursor=5+length;
        if(input.Length<cursor)return false;
        ulong count=length switch
        {
            1=>input[5],
            2=>(ulong)BinaryPrimitives.ReadUInt16LittleEndian(input.AsSpan(5))+256,
            4=>BinaryPrimitives.ReadUInt32LittleEndian(input.AsSpan(5)),
            _=>BinaryPrimitives.ReadUInt64LittleEndian(input.AsSpan(5))
        };
        if(count>Limit)return false;
        size=(int)count;
        return true;
    }

    private static bool Scan(byte[] input,byte[]? output,out int size)
    {
        if(!Header(input,out int cursor,out size))return false;
        int written=0;
        while(true)
        {
            if(input.Length-cursor<3)return false;
            int bits=input[cursor]|input[cursor+1]<<8|input[cursor+2]<<16;
            cursor+=3;
            int type=(bits>>1)&3,count=bits>>3;
            if(type>1||count>MaxBlock||count>size-written||(type==1&&count==0))return false;
            int stored=type==1?1:count;
            if(stored>input.Length-cursor)return false;
            if(output is not null)
            {
                if(type==1)output.AsSpan(written,count).Fill(input[cursor]);
                else input.AsSpan(cursor,count).CopyTo(output.AsSpan(written));
            }
            cursor+=stored;written+=count;
            if((bits&1)!=0)return cursor==input.Length&&written==size;
        }
    }

    internal static int? DecompressedSize(byte[] input)=>Scan(input,null,out var size)?size:null;

    internal static byte[] Decompress(byte[] input)
    {
        if(!Scan(input,null,out var size))throw new InvalidDataException("Unsupported or invalid local Zstd frame.");
        var result=new byte[size];
        if(!Scan(input,result,out _))throw new InvalidDataException("Invalid local Zstd frame.");
        return result;
    }
}

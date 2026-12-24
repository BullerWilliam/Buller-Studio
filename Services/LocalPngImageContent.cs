using System.Buffers.Binary;
using System.IO;
using System.IO.Compression;
using BullerStudio.Models;

namespace BullerStudio.Services;

internal static class LocalPngImageContent
{
    private const int MaxFileBytes=4*1024*1024;
    private const int MaxDimension=512;
    private const int MaxChunks=1024;
    private const string Prefix="rbxasset://assets/";
    private static readonly byte[] Signature=[137,80,78,71,13,10,26,10];
    private static readonly uint[] CrcTable=BuildCrcTable();

    internal sealed record Image(int Width,int Height,byte[] Pixels);

    public static Image ReadRegistered(GameProject project,string uri)
    {
        if(!uri.StartsWith(Prefix,StringComparison.OrdinalIgnoreCase) || uri.Length>1024 ||
            uri.Contains('?') || uri.Contains('#') || string.IsNullOrWhiteSpace(project.ProjectPath))
            throw new InvalidDataException("A local registered PNG URI is required.");
        var relative=Uri.UnescapeDataString(uri[Prefix.Length..]);
        if(relative.Length==0 || relative.Split('/').Any(segment=>segment.Length==0 || segment is "." or ".." ||
            segment.EndsWith(' ') || segment.EndsWith('.') || segment.Any(c=>char.IsControl(c) || c is ':' or '\\' or '<' or '>' or '"' or '|' or '?' or '*' or '#')) ||
            !relative.EndsWith(".png",StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Invalid local PNG asset path.");
        var requested="assets/"+relative;
        var asset=project.Assets.FirstOrDefault(item=>string.Equals(item.RelativePath.Replace('\\','/'),requested,StringComparison.OrdinalIgnoreCase));
        if(asset is null || !Directory.Exists(Path.Combine(project.ProjectPath,"assets")))
            throw new InvalidDataException("PNG asset is not registered in this project.");
        var path=GameProjectStore.GetSafeAssetFilePath(project,asset.RelativePath.Replace('\\',Path.DirectorySeparatorChar).Replace('/',Path.DirectorySeparatorChar));
        var before=new FileInfo(path);
        var length=before.Length;
        var modified=before.LastWriteTimeUtc;
        if(length<=0 || length>MaxFileBytes) throw new InvalidDataException("Local PNG file exceeds the supported size.");
        byte[] bytes;
        using(var stream=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read))
        {
            if(stream.Length!=length) throw new InvalidDataException("PNG asset changed while loading.");
            bytes=new byte[(int)length];
            stream.ReadExactly(bytes);
            if(stream.ReadByte()!=-1) throw new InvalidDataException("PNG asset changed while loading.");
        }
        var after=new FileInfo(path);
        if(!after.Exists || after.Length!=length || after.LastWriteTimeUtc!=modified ||
            (after.Attributes&FileAttributes.ReparsePoint)!=0)
            throw new InvalidDataException("PNG asset changed while loading.");
        return Decode(bytes);
    }

    private static Image Decode(ReadOnlySpan<byte> file)
    {
        if(file.Length<Signature.Length || !file[..8].SequenceEqual(Signature))
            throw new InvalidDataException("Invalid PNG signature.");
        var offset=8;
        var width=0;var height=0;var channels=0;
        var header=false;var palette=false;var data=false;var dataClosed=false;var end=false;
        using var idat=new MemoryStream();
        for(var chunks=0;offset<file.Length && chunks<MaxChunks;chunks++)
        {
            if(file.Length-offset<12) throw new InvalidDataException("Truncated PNG chunk.");
            var length=BinaryPrimitives.ReadUInt32BigEndian(file[offset..]);
            if(length>(uint)(file.Length-offset-12)) throw new InvalidDataException("Truncated PNG chunk data.");
            var count=(int)length;
            var type=file.Slice(offset+4,4);
            foreach(var letter in type)
                if(letter is not (>=65 and <=90 or >=97 and <=122)) throw new InvalidDataException("Invalid PNG chunk type.");
            if((type[2]&32)!=0) throw new InvalidDataException("Invalid reserved PNG chunk bit.");
            var contents=file.Slice(offset+8,count);
            var crc=BinaryPrimitives.ReadUInt32BigEndian(file.Slice(offset+8+count,4));
            if(Crc32(file.Slice(offset+4,4+count))!=crc) throw new InvalidDataException("PNG chunk checksum mismatch.");
            offset+=12+count;
            if(!header && !type.SequenceEqual("IHDR"u8)) throw new InvalidDataException("PNG must begin with IHDR.");
            if(data && !type.SequenceEqual("IDAT"u8)) dataClosed=true;
            if(type.SequenceEqual("IHDR"u8))
            {
                if(header || count!=13) throw new InvalidDataException("Invalid PNG header.");
                var w=BinaryPrimitives.ReadUInt32BigEndian(contents);
                var h=BinaryPrimitives.ReadUInt32BigEndian(contents[4..]);
                if(w is 0 or >MaxDimension || h is 0 or >MaxDimension || contents[8]!=8 ||
                    contents[10]!=0 || contents[11]!=0 || contents[12]!=0)
                    throw new InvalidDataException("Local PNG supports 8-bit non-interlaced images up to 512x512.");
                channels=contents[9] switch {0=>1,2=>3,4=>2,6=>4,_=>0};
                if(channels==0) throw new InvalidDataException("Unsupported local PNG color type.");
                width=(int)w;height=(int)h;header=true;
            }
            else if(type.SequenceEqual("IDAT"u8))
            {
                if(dataClosed) throw new InvalidDataException("PNG IDAT chunks must be contiguous.");
                idat.Write(contents);
                data=true;
            }
            else if(type.SequenceEqual("IEND"u8))
            {
                if(!data || count!=0 || offset!=file.Length) throw new InvalidDataException("Invalid PNG end.");
                end=true;
                break;
            }
            else if(type.SequenceEqual("tRNS"u8))
                throw new InvalidDataException("Separate PNG transparency is not supported; use RGBA or grayscale-alpha.");
            else if(type.SequenceEqual("acTL"u8) || type.SequenceEqual("fcTL"u8) || type.SequenceEqual("fdAT"u8))
                throw new InvalidDataException("Animated PNG is not supported.");
            else if(type.SequenceEqual("PLTE"u8))
            {
                if(palette || data || channels is 1 or 2 || count==0 || count>768 || count%3!=0)
                    throw new InvalidDataException("Invalid optional PNG palette.");
                palette=true;
            }
            else if((type[0]&32)==0) throw new InvalidDataException("Unsupported critical PNG chunk.");
        }
        if(!header || !end || idat.Length<6) throw new InvalidDataException("Incomplete PNG.");
        var stride=width*channels;
        var raw=new byte[(stride+1)*height];
        using(var compressed=new MemoryStream(idat.ToArray(),writable:false))
        using(var inflater=new ZLibStream(compressed,CompressionMode.Decompress))
        {
            inflater.ReadExactly(raw);
            if(inflater.ReadByte()!=-1) throw new InvalidDataException("PNG inflated data exceeds its dimensions.");
        }
        if(BinaryPrimitives.ReadUInt32BigEndian(idat.GetBuffer().AsSpan((int)idat.Length-4,4))!=Adler32(raw))
            throw new InvalidDataException("PNG inflated checksum mismatch.");
        for(var y=0;y<height;y++)
        {
            var start=y*(stride+1);
            var filter=raw[start];
            if(filter>4) throw new InvalidDataException("Unsupported PNG scanline filter.");
            for(var i=0;i<stride;i++)
            {
                var index=start+1+i;
                var left=i>=channels?raw[index-channels]:0;
                var up=y>0?raw[index-stride-1]:0;
                var diagonal=y>0&&i>=channels?raw[index-stride-1-channels]:0;
                var prediction=filter switch {0=>0,1=>left,2=>up,3=>(left+up)/2,4=>Paeth(left,up,diagonal),_=>0};
                raw[index]=unchecked((byte)(raw[index]+prediction));
            }
        }
        var pixels=new byte[width*height*4];
        for(var y=0;y<height;y++)
        for(var x=0;x<width;x++)
        {
            var index=y*(stride+1)+1+x*channels;
            var output=(y*width+x)*4;
            if(channels<=2)
            {
                pixels[output]=pixels[output+1]=pixels[output+2]=raw[index];
                pixels[output+3]=channels==2?raw[index+1]:(byte)255;
            }
            else
            {
                pixels[output]=raw[index];pixels[output+1]=raw[index+1];pixels[output+2]=raw[index+2];
                pixels[output+3]=channels==4?raw[index+3]:(byte)255;
            }
        }
        return new Image(width,height,pixels);
    }

    private static int Paeth(int left,int up,int diagonal)
    {
        var prediction=left+up-diagonal;
        var l=Math.Abs(prediction-left);var u=Math.Abs(prediction-up);var d=Math.Abs(prediction-diagonal);
        return l<=u && l<=d?left:u<=d?up:diagonal;
    }

    private static uint[] BuildCrcTable()
    {
        var table=new uint[256];
        for(var i=0;i<table.Length;i++)
        {
            var value=(uint)i;
            for(var bit=0;bit<8;bit++) value=(value&1)==0?value>>1:0xedb88320u^(value>>1);
            table[i]=value;
        }
        return table;
    }

    private static uint Crc32(ReadOnlySpan<byte> bytes)
    {
        var value=uint.MaxValue;
        foreach(var b in bytes) value=CrcTable[(value^b)&255]^(value>>8);
        return ~value;
    }

    private static uint Adler32(ReadOnlySpan<byte> bytes)
    {
        uint a=1,b=0;
        foreach(var value in bytes){a=(a+value)%65521;b=(b+a)%65521;}
        return b<<16|a;
    }
}

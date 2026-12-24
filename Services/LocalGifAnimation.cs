using System.IO;
using System.Text;
using BullerStudio.Models;

namespace BullerStudio.Services;

public static class LocalGifAnimation
{
    public const int MaxDecodedBytes=8*1024*1024;
    public const int MaxTotalBytes=64*1024*1024;
    public const int MaxFileBytes=8*1024*1024;
    public const string AssetPrefix="buller-asset://";

    internal static ProjectAsset? ResolveRegisteredAsset(GameProject project,string uri)
    {
        if(string.IsNullOrEmpty(uri)||string.IsNullOrWhiteSpace(project.ProjectPath))return null;
        var path=LocalImageAdornmentAsset.LocalPath(uri);
        var asset=uri.StartsWith(AssetPrefix,StringComparison.OrdinalIgnoreCase)
            ?project.Assets.FirstOrDefault(a=>string.Equals(a.Id,uri[AssetPrefix.Length..],StringComparison.OrdinalIgnoreCase))
            :path is null?null:project.Assets.FirstOrDefault(a=>string.Equals(a.RelativePath.Replace('\\','/'),path,StringComparison.OrdinalIgnoreCase));
        if(asset is null||!string.Equals(Path.GetExtension(asset.RelativePath),".gif",StringComparison.OrdinalIgnoreCase))return null;
        return asset;
    }

    public static LocalGifClip? Load(GameProject project,string uri)
    {
        var asset=ResolveRegisteredAsset(project,uri);
        if(asset is null)return null;
        try
        {
            var resolved=GameProjectStore.GetSafeAssetFilePath(project,asset.RelativePath.Replace('\\',Path.DirectorySeparatorChar).Replace('/',Path.DirectorySeparatorChar));
            using var input=new FileStream(resolved,FileMode.Open,FileAccess.Read,FileShare.Read);
            if(input.Length<14||input.Length>MaxFileBytes)return null;
            var bytes=new byte[(int)input.Length];
            input.ReadExactly(bytes);
            return Decode(bytes);
        }
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or InvalidDataException or ArgumentException or NotSupportedException or OverflowException)
        {return null;}
    }
    public static LocalGifClip Decode(byte[] file)
    {
        if(file.Length<14||file.Length>MaxFileBytes)throw new InvalidDataException("Invalid GIF length.");
        using var stream=new MemoryStream(file,false);
        using var reader=new BinaryReader(stream,Encoding.ASCII);
        var signature=Encoding.ASCII.GetString(reader.ReadBytes(6));
        if(signature is not ("GIF87a" or "GIF89a"))throw new InvalidDataException("Invalid GIF signature.");
        int width=reader.ReadUInt16(),height=reader.ReadUInt16();
        if(width is <1 or >512||height is <1 or >512)throw new InvalidDataException("Local GIF dimensions exceed 512 pixels.");
        byte packed=reader.ReadByte(),backgroundIndex=reader.ReadByte();reader.ReadByte();
        byte[] ReadExact(int length)
        {var data=reader.ReadBytes(length);if(data.Length!=length)throw new EndOfStreamException();return data;}
        byte[] Palette(byte flags)=>ReadExact(3*(2<<(flags&7)));
        byte[]? global=(packed&128)!=0?Palette(packed):null;
        var canvas=new byte[checked(width*height*4)];
        var frames=new List<LocalGifFrame>();double time=0;int disposal=0,delay=10,transparent=-1;
        byte[] SubBlocks()
        {
            using var result=new MemoryStream();
            while(true)
            {int size=reader.ReadByte();if(size==0)return result.ToArray();result.Write(ReadExact(size));}
        }
        void ClearRect(int x,int y,int w,int h,int transparentIndex)
        {
            bool opaque=global is not null&&backgroundIndex*3+2<global.Length&&backgroundIndex!=transparentIndex;
            for(int row=y;row<y+h;row++)for(int col=x;col<x+w;col++)
            {
                int index=(row*width+col)*4;
                canvas[index]=opaque?global![backgroundIndex*3+2]:(byte)0;
                canvas[index+1]=opaque?global![backgroundIndex*3+1]:(byte)0;
                canvas[index+2]=opaque?global![backgroundIndex*3]:(byte)0;
                canvas[index+3]=opaque?(byte)255:(byte)0;
            }
        }
        while(true)
        {
            byte kind=reader.ReadByte();
            if(kind==0x3B)break;
            if(kind==0x21)
            {
                byte extension=reader.ReadByte();
                if(extension==0xF9)
                {
                    if(reader.ReadByte()!=4)throw new InvalidDataException("Invalid graphic control extension.");
                    var flags=reader.ReadByte();disposal=(flags>>2)&7;delay=reader.ReadUInt16();var index=reader.ReadByte();
                    transparent=(flags&1)!=0?index:-1;
                    if(disposal>3||reader.ReadByte()!=0)throw new InvalidDataException("Unsupported disposal mode.");
                }
                else
                {
                    if(extension==0x01)throw new InvalidDataException("GIF plain text rendering is unsupported.");
                    SubBlocks();
                }
                continue;
            }
            if(kind!=0x2C)throw new InvalidDataException("Invalid GIF block.");
            int left=reader.ReadUInt16(),top=reader.ReadUInt16(),w=reader.ReadUInt16(),h=reader.ReadUInt16();
            byte flagsImage=reader.ReadByte();
            if(w<1||h<1||left+w>width||top+h>height||frames.Count>=256||
                (long)(frames.Count+1)*canvas.Length>MaxDecodedBytes)throw new InvalidDataException("Local GIF frame bounds exceeded.");
            var palette=(flagsImage&128)!=0?Palette(flagsImage):global??throw new InvalidDataException("GIF color table missing.");
            int codeSize=reader.ReadByte();
            var indexes=Lzw(SubBlocks(),codeSize,checked(w*h));
            if(frames.Count==0)ClearRect(0,0,width,height,transparent);
            var prior=disposal==3?(byte[])canvas.Clone():null;
            int pixel=0;
            IEnumerable<int> Rows()
            {
                if((flagsImage&64)==0){for(int y=0;y<h;y++)yield return y;yield break;}
                foreach(var (start,step) in new[]{(0,8),(4,8),(2,4),(1,2)})for(int y=start;y<h;y+=step)yield return y;
            }
            foreach(int y in Rows())for(int x=0;x<w;x++)
            {
                int color=indexes[pixel++];if(color==transparent)continue;
                if(color*3+2>=palette.Length)throw new InvalidDataException("GIF palette index out of bounds.");
                int i=((top+y)*width+left+x)*4;
                canvas[i]=palette[color*3+2];canvas[i+1]=palette[color*3+1];canvas[i+2]=palette[color*3];canvas[i+3]=255;
            }
            double duration=Math.Max(2,delay)/100d;
            frames.Add(new(time,duration,(byte[])canvas.Clone()));time+=duration;
            if(disposal==2)ClearRect(left,top,w,h,transparent);
            else if(disposal==3)canvas=prior!;
            disposal=0;delay=10;transparent=-1;
        }
        if(frames.Count==0)throw new InvalidDataException("GIF contains no image frames.");
        return new(width,height,frames.ToArray(),time);
    }
    private static byte[] Lzw(byte[] codes,int minimum,int count)
    {
        if(minimum is <2 or >8)throw new InvalidDataException("Invalid GIF LZW size.");
        var prefix=new int[4096];var suffix=new byte[4096];var stack=new byte[4097];var result=new byte[count];
        int clear=1<<minimum,end=clear+1,next=end+1,bits=minimum+1,previous=-1,position=0,output=0;
        bool cleared=false;
        for(int i=0;i<clear;i++)suffix[i]=(byte)i;
        while(position+bits<=codes.Length*8)
        {
            int code=0;for(int bit=0;bit<bits;bit++,position++)code|=((codes[position/8]>>(position%8))&1)<<bit;
            if(code==clear){next=end+1;bits=minimum+1;previous=-1;cleared=true;continue;}
            if(!cleared)throw new InvalidDataException("GIF LZW clear code missing.");
            if(code==end){if(output==count)return result;throw new InvalidDataException("GIF pixel count mismatch.");}
            int item=code,length=0;bool special=code==next;
            if(code>next||special&&previous<0)throw new InvalidDataException("Invalid GIF LZW code.");
            if(special)item=previous;
            while(item>=clear)
            {
                if(item<=end||item>=next||length>=4096)throw new InvalidDataException("Invalid GIF LZW table.");
                stack[length++]=suffix[item];item=prefix[item];
            }
            byte first=(byte)item;stack[length++]=first;
            if(output+length+(special?1:0)>count)throw new InvalidDataException("GIF decompression bound exceeded.");
            while(length>0)result[output++]=stack[--length];
            if(special)result[output++]=first;
            if(previous>=0&&next<4096)
            {
                prefix[next]=previous;suffix[next]=first;next++;
                if(next==(1<<bits)&&bits<12)bits++;
            }
            previous=code;
        }
        throw new InvalidDataException("GIF LZW end code missing.");
    }
}

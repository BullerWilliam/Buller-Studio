using System.Text;

namespace BullerStudio.Services;

public static class LocalTextBoxBytePositions
{
    private static bool IsBoundary(string text,int index)=>index>=0 && index<=text.Length
        && !(index>0 && index<text.Length && (char.IsHighSurrogate(text[index-1]) && char.IsLowSurrogate(text[index])
            || text[index-1]=='\r' && text[index]=='\n'));

    public static int ToBytePosition(string text,int utf16Index)=>IsBoundary(text,utf16Index)
        ? Encoding.UTF8.GetByteCount(text.AsSpan(0,utf16Index))+1 : -1;

    public static bool TryToUtf16(string text,int bytePosition,out int utf16Index)
    {
        utf16Index=0;
        if(bytePosition<1) return false;
        var current=1;
        while(utf16Index<text.Length && current<bytePosition)
        {
            var width=utf16Index+1<text.Length && char.IsHighSurrogate(text[utf16Index]) && char.IsLowSurrogate(text[utf16Index+1])?2:1;
            current+=Encoding.UTF8.GetByteCount(text.AsSpan(utf16Index,width));
            utf16Index+=width;
        }
        return current==bytePosition && IsBoundary(text,utf16Index);
    }
}

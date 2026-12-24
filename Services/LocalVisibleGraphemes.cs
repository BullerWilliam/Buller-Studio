using System.Globalization;

namespace BullerStudio.Services;

public static class LocalVisibleGraphemes
{
    public static int VisibleLength(string value,int limit)
    {
        if(limit<0)return value.Length;
        var index=0;
        for(var count=0;count<limit&&index<value.Length;count++)
            index+=StringInfo.GetNextTextElementLength(value.AsSpan(index));
        return index;
    }
}

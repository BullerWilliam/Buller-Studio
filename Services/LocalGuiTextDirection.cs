using System.Globalization;
using System.Text;

namespace BullerStudio.Services;

public static class LocalGuiTextDirection
{
    public static bool IsRightToLeft(string mode,string text)
    {
        if(mode=="RightToLeft")return true;
        if(mode=="LeftToRight")return false;
        var isolateDepth=0;
        foreach(var rune in text.EnumerateRunes())
        {
            var code=rune.Value;
            if(code is >=0x2066 and <=0x2068){isolateDepth++;continue;}
            if(code==0x2069){if(isolateDepth>0)isolateDepth--;continue;}
            if(isolateDepth>0)continue;
            if(code==0x200E)return false;
            if(code is 0x200F or 0x061C or 0x05BE or 0x05C0 or 0x05C3 or 0x05C6)return true;
            if(Rune.GetUnicodeCategory(rune) is not (UnicodeCategory.UppercaseLetter or UnicodeCategory.LowercaseLetter or UnicodeCategory.TitlecaseLetter or UnicodeCategory.ModifierLetter or UnicodeCategory.OtherLetter))continue;
            return code is >=0x0590 and <=0x08FF or >=0xFB1D and <=0xFDFF or >=0xFE70 and <=0xFEFF
                or >=0x10800 and <=0x10FFF or >=0x1E800 and <=0x1EEFF;
        }
        return false;
    }
}

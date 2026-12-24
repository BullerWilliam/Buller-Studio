using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private static bool IsLocalGuiFontMember(SceneNode node,string name)=>node.Type is ("TextLabel" or "TextButton" or "TextBox")
        && (name.Equals("Font",StringComparison.OrdinalIgnoreCase)||name.Equals("FontFace",StringComparison.OrdinalIgnoreCase));

    private DynValue GetLocalGuiFont(SceneNode node,string name)
    {
        var face=node.GuiFontFace??new();
        return name.Equals("FontFace",StringComparison.OrdinalIgnoreCase)
            ?MakeChatFont(face):DynValue.NewString(LocalTextFontMap.LegacyNameFor(face,node.GuiFontLegacyName));
    }

    private DynValue SetLocalGuiFont(SceneNode node,string name,DynValue value)
    {
        if(!instances.ContainsKey(node.Id))throw new ScriptRuntimeException("Text GUI object is no longer live.");
        var previousFace=node.GuiFontFace??new();
        var previousLegacy=LocalTextFontMap.LegacyNameFor(previousFace,node.GuiFontLegacyName);
        LocalFontFaceData nextFace;
        string nextLegacy;
        if(name.Equals("FontFace",StringComparison.OrdinalIgnoreCase))
        {
            if(value.Type!=DataType.Table||!chatFonts.TryGetValue(value.Table,out var font)
                ||!LocalTextFontMap.TryNativeFont(font.Data,out _,out _,out _))
                throw new ScriptRuntimeException("FontFace requires a Font with a supported local family, weight and style.");
            nextFace=font.Data;
            nextLegacy=LocalTextFontMap.LegacyNameFor(nextFace,previousLegacy);
        }
        else
        {
            if(value.Type!=DataType.String||!LocalTextFontMap.TryLegacyFont(value.String,out nextFace))
                throw new ScriptRuntimeException("Font requires a supported local Enum.Font.");
            nextLegacy=value.String;
        }
        if(previousFace==nextFace&&previousLegacy==nextLegacy)return DynValue.Nil;
        node.GuiFontFace=nextFace;
        node.GuiFontLegacyName=nextLegacy;
        if(previousLegacy!=nextLegacy)NotifyPropertyChanged(node,"Font",DynValue.NewString(nextLegacy));
        if(previousFace!=nextFace && instances.ContainsKey(node.Id)&&node.GuiFontFace==nextFace)
            NotifyPropertyChanged(node,"FontFace",MakeChatFont(nextFace));
        return DynValue.Nil;
    }
}

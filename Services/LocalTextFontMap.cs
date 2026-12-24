using BullerStudio.Models;

namespace BullerStudio.Services;

public sealed record LocalTextMeasureRequest(string Text, double Size, string NativeFamily, int Weight, bool Italic, double Width, double Height, bool RichText=false);

internal static class LocalTextFontMap
{
    private static readonly Dictionary<string, (string Family, string Weight, string Style)> Legacy = new(StringComparer.Ordinal)
    {
        ["Legacy"]=("Arial","Regular","Normal"), ["Arial"]=("Arimo","Regular","Normal"),
        ["ArialBold"]=("Arimo","Bold","Normal"), ["Arimo"]=("Arimo","Regular","Normal"),
        ["ArimoBold"]=("Arimo","Bold","Normal"), ["SourceSans"]=("SourceSansPro","Regular","Normal"),
        ["SourceSansBold"]=("SourceSansPro","Bold","Normal"), ["SourceSansLight"]=("SourceSansPro","Light","Normal"),
        ["SourceSansItalic"]=("SourceSansPro","Regular","Italic"), ["SourceSansSemibold"]=("SourceSansPro","SemiBold","Normal"),
        ["Code"]=("Inconsolata","Regular","Normal"), ["Gotham"]=("Montserrat","Regular","Normal"),
        ["GothamMedium"]=("Montserrat","Medium","Normal"), ["GothamBold"]=("Montserrat","Bold","Normal"),
        ["GothamBlack"]=("Montserrat","Heavy","Normal"), ["Roboto"]=("Roboto","Regular","Normal"),
        ["RobotoMono"]=("RobotoMono","Regular","Normal"), ["BuilderSans"]=("BuilderSans","Regular","Normal"),
        ["BuilderSansMedium"]=("BuilderSans","Medium","Normal"), ["BuilderSansBold"]=("BuilderSans","Bold","Normal"),
        ["BuilderSansExtraBold"]=("BuilderSans","ExtraBold","Normal"), ["Garamond"]=("Garamond","Regular","Normal"),
        ["FredokaOne"]=("FredokaOne","Regular","Normal")
    };

    internal static IEnumerable<string> LegacyNames => Legacy.Keys;

    internal static bool TryLegacyFont(string name, out LocalFontFaceData face)
    {
        face = new();
        if (!Legacy.TryGetValue(name, out var data)) return false;
        face = new LocalFontFaceData { Family = "rbxasset://fonts/families/" + data.Family + ".json", Weight=data.Weight, Style=data.Style };
        return true;
    }

    internal static string LegacyNameFor(LocalFontFaceData face,string? preferred=null)
    {
        if(preferred is not null && TryLegacyFont(preferred,out var preferredFace) && preferredFace==face)return preferred;
        foreach(var name in LegacyNames)
            if(TryLegacyFont(name,out var candidate)&&candidate==face)return name;
        return "Unknown";
    }

    internal static bool TryRichFamily(string value,bool legacyFace,out string family,out int? weight,out bool italic)
    {
        if(legacyFace&&TryLegacyFont(value,out var face)&&TryNativeFont(face,out family,out var nativeWeight,out italic))
        {
            weight=nativeWeight;return true;
        }
        var uri=legacyFace?"rbxasset://fonts/families/"+value+".json":value;
        weight=null;
        return TryNativeFont(new LocalFontFaceData {Family=uri},out family,out _,out italic);
    }

    internal static bool TryNativeFont(LocalFontFaceData face, out string family, out int weight, out bool italic)
    {
        family = face.Family switch
        {
            "rbxasset://fonts/families/Arial.json" or "rbxasset://fonts/families/Arimo.json" => "Arial",
            "rbxasset://fonts/families/SourceSansPro.json" or "rbxasset://fonts/families/BuilderSans.json" => "Segoe UI",
            "rbxasset://fonts/families/Inconsolata.json" or "rbxasset://fonts/families/RobotoMono.json" => "Consolas",
            "rbxasset://fonts/families/Montserrat.json" or "rbxasset://fonts/families/Roboto.json" => "Arial",
            "rbxasset://fonts/families/Garamond.json" => "Times New Roman",
            "rbxasset://fonts/families/FredokaOne.json" => "Comic Sans MS",
            _ => ""
        };
        var weightIndex = Array.IndexOf(LocalFontFaceData.Weights, face.Weight);
        weight = (weightIndex+1)*100;
        italic = face.Style == "Italic";
        return family.Length != 0 && weightIndex >= 0 && LocalFontFaceData.Styles.Contains(face.Style);
    }
}

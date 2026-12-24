using System.Globalization;
using System.IO;
using System.Xml;

namespace BullerStudio.Services;

internal static class LocalRichText
{
    internal sealed record Style(bool Bold=false,bool Italic=false,bool Underline=false,bool Strike=false,string? Color=null,double? Size=null,int? Weight=null,string? NativeFamily=null,int? FaceWeight=null,bool FaceItalic=false,double? Transparency=null,bool Uppercase=false)
    {
        internal int? EffectiveWeight=>Weight??(Bold?700:FaceWeight);
        internal bool EffectiveItalic=>Italic||FaceItalic;
    }
    internal sealed record Segment(string Text,Style Style);
    internal sealed record Document(string Text,IReadOnlyList<Segment> Segments);

    internal static Document Parse(string value)
    {
        Document Literal()=>new(value,[new(value,new())]);
        if(value.Length>65536)return Literal();
        var segments=new List<Segment>();
        var styles=new Stack<Style>();
        styles.Push(new());
        try
        {
            using var reader=XmlReader.Create(new StringReader(value),new XmlReaderSettings
            {
                ConformanceLevel=ConformanceLevel.Fragment,DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null,
                MaxCharactersInDocument=65536,IgnoreComments=true
            });
            while(reader.Read())
            {
                switch(reader.NodeType)
                {
                    case XmlNodeType.Element:
                        if(reader.Depth>32||reader.NamespaceURI.Length!=0)return Literal();
                        var style=styles.Peek();
                        if(reader.Name=="br" && reader.AttributeCount==0 && reader.IsEmptyElement)
                        {
                            segments.Add(new("\n",style));
                            break;
                        }
                        if(reader.Name=="font")
                        {
                            if(reader.AttributeCount==0)return Literal();
                            var faceSpecified=false;
                            while(reader.MoveToNextAttribute())
                            {
                                if(reader.NamespaceURI.Length!=0)return Literal();
                                switch(reader.Name)
                                {
                                    case "color":
                                        if(!TryColor(reader.Value,out var color))return Literal();
                                        style=style with {Color=color};break;
                                    case "size":
                                        if(!double.TryParse(reader.Value,NumberStyles.Float,CultureInfo.InvariantCulture,out var size)||!double.IsFinite(size)||size<1||size>1000)return Literal();
                                        style=style with {Size=size};break;
                                    case "face":
                                    case "family":
                                        if(faceSpecified||!LocalTextFontMap.TryRichFamily(reader.Value,reader.Name=="face",out var family,out var faceWeight,out var faceItalic))return Literal();
                                        faceSpecified=true;
                                        style=style with {NativeFamily=family,FaceWeight=faceWeight,FaceItalic=faceItalic};break;
                                    case "transparency":
                                        if(!double.TryParse(reader.Value,NumberStyles.Float,CultureInfo.InvariantCulture,out var transparency)||!double.IsFinite(transparency)||transparency<0||transparency>1)return Literal();
                                        style=style with {Transparency=transparency};break;
                                    case "weight":
                                        if(!TryWeight(reader.Value,out var weight))return Literal();
                                        style=style with {Weight=weight,Bold=false};break;
                                    default:return Literal();
                                }
                            }
                            reader.MoveToElement();
                        }
                        else
                        {
                            if(reader.AttributeCount!=0)return Literal();
                            style=reader.Name switch
                            {
                                "b"=>style with {Bold=true,Weight=null}, "i"=>style with {Italic=true},
                                "u"=>style with {Underline=true}, "s"=>style with {Strike=true},
                                "uppercase" or "uc"=>style with {Uppercase=true}, _=>null
                            };
                            if(style is null)return Literal();
                        }
                        if(!reader.IsEmptyElement)styles.Push(style);
                        break;
                    case XmlNodeType.EndElement:
                        styles.Pop();
                        break;
                    case XmlNodeType.Text:
                    case XmlNodeType.Whitespace:
                    case XmlNodeType.SignificantWhitespace:
                        var activeStyle=styles.Peek();
                        segments.Add(new(activeStyle.Uppercase?reader.Value.ToUpperInvariant():reader.Value,activeStyle));
                        break;
                    default:return Literal();
                }
            }
            return new(string.Concat(segments.Select(x=>x.Text)),segments);
        }
        catch(XmlException){return Literal();}
    }

    private static bool TryWeight(string value,out int weight)
    {
        weight=value.ToLowerInvariant() switch
        {
            "thin"=>100,"extralight"=>200,"light"=>300,"regular"=>400,"medium"=>500,"semibold"=>600,
            "bold"=>700,"extrabold"=>800,"heavy"=>900,_=>0
        };
        if(weight!=0)return true;
        return int.TryParse(value,NumberStyles.Integer,CultureInfo.InvariantCulture,out weight)&&weight is >=100 and <=900&&weight%100==0;
    }

    internal static double RenderSize(double size,double scale=1)=>Math.Clamp(size*(double.IsFinite(scale)&&scale>0?scale:1),1,1000);

    private static bool TryColor(string? value,out string color)
    {
        color="";
        if(value is null)return false;
        if(value.Length==7&&value[0]=='#'&&uint.TryParse(value.AsSpan(1),NumberStyles.AllowHexSpecifier,CultureInfo.InvariantCulture,out var number))
        {
            color=$"#{number:X6}";return true;
        }
        if(!value.StartsWith("rgb(",StringComparison.Ordinal)||!value.EndsWith(')'))return false;
        var parts=value[4..^1].Split(',');
        if(parts.Length!=3||!byte.TryParse(parts[0],NumberStyles.Integer,CultureInfo.InvariantCulture,out var red)
            ||!byte.TryParse(parts[1],NumberStyles.Integer,CultureInfo.InvariantCulture,out var green)
            ||!byte.TryParse(parts[2],NumberStyles.Integer,CultureInfo.InvariantCulture,out var blue))return false;
        color=$"#{red:X2}{green:X2}{blue:X2}";return true;
    }
}

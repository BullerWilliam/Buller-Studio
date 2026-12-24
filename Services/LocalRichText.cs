using System.Globalization;
using System.IO;
using System.Xml;

namespace BullerStudio.Services;

internal static class LocalRichText
{
    internal sealed record Style(bool Bold=false,bool Italic=false,bool Underline=false,bool Strike=false,string? Color=null);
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
                            if(reader.AttributeCount!=1||!TryColor(reader.GetAttribute("color"),out var color))return Literal();
                            style=style with {Color=color};
                        }
                        else
                        {
                            if(reader.AttributeCount!=0)return Literal();
                            style=reader.Name switch
                            {
                                "b"=>style with {Bold=true}, "i"=>style with {Italic=true},
                                "u"=>style with {Underline=true}, "s"=>style with {Strike=true}, _=>null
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
                        segments.Add(new(reader.Value,styles.Peek()));
                        break;
                    default:return Literal();
                }
            }
            return new(string.Concat(segments.Select(x=>x.Text)),segments);
        }
        catch(XmlException){return Literal();}
    }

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

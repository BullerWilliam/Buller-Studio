using System.Runtime.CompilerServices;
using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private sealed class LocalFontState(LocalFontFaceData value) { public LocalFontFaceData Data = value; }
    private readonly ConditionalWeakTable<Table, LocalFontState> chatFonts = new();
    private Table? chatFontMetatable;
    private static readonly string[] TextChatMembers = ["Text", "PrefixText", "Translation"];
    private static readonly string[] BubbleChatMembers = ["Text", "PrefixText", "Translation", "BackgroundColor3", "BackgroundTransparency", "FontFace", "TailVisible", "TextColor3", "TextSize"];

    private void InstallChatFontEnums(Table enums)
    {
        foreach (var (name, values) in new[] { ("FontWeight", LocalFontFaceData.Weights), ("FontStyle", LocalFontFaceData.Styles) })
        {
            var table = new Table(script);
            foreach (var value in values) table.Set(value, DynValue.NewString(value));
            enums.Set(name, DynValue.NewTable(table));
        }
    }

    private void InstallChatFont()
    {
        chatFontMetatable=null;
        var font = new Table(script);
        foreach (var method in new[] { "new", "fromName", "fromId" })
            font.Set(method, DynValue.NewCallback((_, args) =>
            {
                if (args.Count is < 1 or > 3) throw new ScriptRuntimeException("Font constructor expects a family, optional weight and style.");
                string family;
                if (method == "fromId")
                {
                    if (args[0].Type != DataType.Number || args[0].Number < 1 || args[0].Number > 9007199254740991d || Math.Truncate(args[0].Number) != args[0].Number)
                        throw new ScriptRuntimeException("Font asset ID must be a positive exact integer.");
                    family = "rbxassetid://" + ((long)args[0].Number).ToString(System.Globalization.CultureInfo.InvariantCulture);
                }
                else
                {
                    if (args[0].Type != DataType.String || !LocalFontFaceData.IsFamilyValid(args[0].String))
                        throw new ScriptRuntimeException("Font family must be a nonempty string.");
                    family = args[0].String;
                    if (method == "fromName")
                    {
                        if (family.Any(character => !char.IsAsciiLetterOrDigit(character) && character != '_' && character != '-'))
                            throw new ScriptRuntimeException("Font family name contains invalid characters.");
                        family = "rbxasset://fonts/families/" + family + ".json";
                    }
                }
                var weight = args.Count > 1 && !args[1].IsNil() ? args[1].Type == DataType.String ? args[1].String : string.Empty : "Regular";
                var style = args.Count > 2 && !args[2].IsNil() ? args[2].Type == DataType.String ? args[2].String : string.Empty : "Normal";
                if (!LocalFontFaceData.Weights.Contains(weight) || !LocalFontFaceData.Styles.Contains(style))
                    throw new ScriptRuntimeException("Invalid font weight or style.");
                return MakeChatFont(new LocalFontFaceData { Family = family, Weight = weight, Style = style });
            }));
        font.Set("fromEnum", DynValue.NewCallback((_, args) =>
        {
            if (args.Count != 1 || args[0].Type != DataType.String || !LocalTextFontMap.TryLegacyFont(args[0].String, out var face))
                throw new ScriptRuntimeException("Font.fromEnum expects a supported local Enum.Font.");
            return MakeChatFont(face);
        }));
        script.Globals.Set("Font", DynValue.NewTable(font));
    }

    private DynValue MakeChatFont(LocalFontFaceData data)
    {
        var table = new Table(script);
        var state = new LocalFontState(data);
        runtimeTypeTags.Add(table, new LuaXTypeTag("Font"));
        chatFonts.Add(table, state);
        table.MetaTable=chatFontMetatable??=CreateChatFontMetatable();
        return DynValue.NewTable(table);
    }

    private Table CreateChatFontMetatable()
    {
        var meta=new Table(script);
        meta.Set("__index",DynValue.NewCallback((_,args)=>
        {
            if(args.Count<2||args[0].Type!=DataType.Table||args[1].Type!=DataType.String||!chatFonts.TryGetValue(args[0].Table,out var state))
                return DynValue.Nil;
            return args[1].String switch
            {
                "Family"=>DynValue.NewString(state.Data.Family),
                "Weight"=>DynValue.NewString(state.Data.Weight),
                "Style"=>DynValue.NewString(state.Data.Style),
                "Bold"=>DynValue.NewBoolean(state.Data.Weight is "SemiBold" or "Bold" or "ExtraBold" or "Heavy"),
                _=>DynValue.Nil
            };
        }));
        meta.Set("__newindex",DynValue.NewCallback((_,args)=>
        {
            if(args.Count<3||args[0].Type!=DataType.Table||args[1].Type!=DataType.String||!chatFonts.TryGetValue(args[0].Table,out var state))
                throw new ScriptRuntimeException("Invalid Font property.");
            var value=args[2];
            state.Data=args[1].String switch
            {
                "Bold" when value.Type==DataType.Boolean=>state.Data with {Weight=value.Boolean?"Bold":"Regular"},
                "Family" when value.Type==DataType.String&&LocalFontFaceData.IsFamilyValid(value.String)=>state.Data with {Family=value.String},
                "Weight" when value.Type==DataType.String&&LocalFontFaceData.Weights.Contains(value.String)=>state.Data with {Weight=value.String},
                "Style" when value.Type==DataType.String&&LocalFontFaceData.Styles.Contains(value.String)=>state.Data with {Style=value.String},
                _=>throw new ScriptRuntimeException("Invalid Font property.")
            };
            return DynValue.Nil;
        }));
        meta.Set("__eq",DynValue.NewCallback((_,args)=>DynValue.NewBoolean(args.Count==2
            && args[0].Type==DataType.Table&&args[1].Type==DataType.Table
            && chatFonts.TryGetValue(args[0].Table,out var left)&&chatFonts.TryGetValue(args[1].Table,out var right)&&left.Data==right.Data)));
        return meta;
    }

    private static string? ChatMessageProperty(SceneNode node, string name) =>
        (node.Type == "BubbleChatMessageProperties" ? BubbleChatMembers : node.Type == "TextChatMessageProperties" ? TextChatMembers : [])
        .FirstOrDefault(candidate => candidate.Equals(name, StringComparison.OrdinalIgnoreCase));

    private DynValue GetChatMessageProperty(SceneNode node, string name)
    {
        var data = node.ChatMessageProperties ?? new ChatMessagePropertiesData();
        return name switch
        {
            "Text" => DynValue.NewString(data.Text),
            "PrefixText" => DynValue.NewString(data.PrefixText),
            "Translation" => DynValue.NewString(data.Translation),
            "BackgroundColor3" => CreateColor(data.BackgroundColor[0], data.BackgroundColor[1], data.BackgroundColor[2]),
            "TextColor3" => CreateColor(data.TextColor[0], data.TextColor[1], data.TextColor[2]),
            "BackgroundTransparency" => DynValue.NewNumber(data.BackgroundTransparency),
            "TailVisible" => DynValue.NewBoolean(data.TailVisible),
            "TextSize" => DynValue.NewNumber(data.TextSize),
            "FontFace" => MakeChatFont(data.FontFace),
            _ => DynValue.Nil
        };
    }

    private DynValue SetChatMessageProperty(SceneNode node, string name, DynValue value)
    {
        if (!instances.ContainsKey(node.Id)) return DynValue.Nil;
        var before = GetChatMessageProperty(node, name);
        if (before.Type != value.Type) throw new ScriptRuntimeException("Chat message property has the wrong type.");
        var data = node.ChatMessageProperties ?? new ChatMessagePropertiesData();
        if (name == "FontFace")
        {
            if (!chatFonts.TryGetValue(value.Table, out var font)) throw new ScriptRuntimeException("FontFace must be a Font.");
            if (font.Data == data.FontFace) return DynValue.Nil;
            data.FontFace = font.Data;
        }
        else if (name is "TextColor3" or "BackgroundColor3")
        {
            if (!TryReadContrastColor(value, out var channels)) throw new ScriptRuntimeException("Chat color must be a Color3.");
            if (channels.SequenceEqual(name == "TextColor3" ? data.TextColor : data.BackgroundColor)) return DynValue.Nil;
            if (name == "TextColor3") data.TextColor = channels; else data.BackgroundColor = channels;
        }
        else if (name == "TextSize")
        {
            if (!ChatMessagePropertiesData.ValidTextSize(value.Number)) throw new ScriptRuntimeException("TextSize must be a positive exact integer.");
            if (data.TextSize == value.Number) return DynValue.Nil;
            data.TextSize = (long)value.Number;
        }
        else if (name == "BackgroundTransparency")
        {
            if (!double.IsFinite(value.Number)) throw new ScriptRuntimeException("BackgroundTransparency must be finite.");
            var alpha = Math.Clamp(value.Number, 0, 1);
            if (data.BackgroundTransparency == alpha) return DynValue.Nil;
            data.BackgroundTransparency = alpha;
        }
        else if (name == "TailVisible")
        {
            if (data.TailVisible == value.Boolean) return DynValue.Nil;
            data.TailVisible = value.Boolean;
        }
        else
        {
            if (before.String == value.String) return DynValue.Nil;
            if (name == "Text") data.Text = value.String;
            else if (name == "PrefixText") data.PrefixText = value.String;
            else if (name == "Translation") data.Translation = value.String;
        }
        node.ChatMessageProperties = data;
        NotifyPropertyChanged(node, name, GetChatMessageProperty(node, name));
        return DynValue.Nil;
    }
}

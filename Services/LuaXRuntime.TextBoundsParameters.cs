using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private static readonly string[] TextBoundsNames = ["Text", "RichText", "Size", "Width", "Font"];
    private static string? TextBoundsProperty(SceneNode node, string name) =>
        node.Type == "GetTextBoundsParams" ? TextBoundsNames.FirstOrDefault(candidate => candidate.Equals(name, StringComparison.OrdinalIgnoreCase)) : null;

    private DynValue GetTextBoundsProperty(SceneNode node, string name)
    {
        var data = node.TextBoundsParameters ?? new TextBoundsParametersData();
        return name switch
        {
            "Text" => DynValue.NewString(data.Text),
            "RichText" => DynValue.NewBoolean(data.RichText),
            "Size" => DynValue.NewNumber(data.Size),
            "Width" => DynValue.NewNumber(data.Width),
            "Font" => MakeChatFont(data.Font),
            _ => DynValue.Nil
        };
    }

    private DynValue SetTextBoundsProperty(SceneNode node, string name, DynValue value)
    {
        if (!instances.ContainsKey(node.Id)) return DynValue.Nil;
        var before = GetTextBoundsProperty(node, name);
        if (before.Type != value.Type) throw new ScriptRuntimeException("GetTextBoundsParams property has the wrong type.");
        var data = node.TextBoundsParameters ?? new TextBoundsParametersData();
        if (name == "Font")
        {
            if (!chatFonts.TryGetValue(value.Table, out var font)) throw new ScriptRuntimeException("Font must be a Font value.");
            if (font.Data == data.Font) return DynValue.Nil;
            data.Font = font.Data;
        }
        else if (name == "Text")
        {
            if (data.Text == value.String) return DynValue.Nil;
            data.Text = value.String;
        }
        else if (name == "RichText")
        {
            if (data.RichText == value.Boolean) return DynValue.Nil;
            data.RichText = value.Boolean;
        }
        else
        {
            if (!TextBoundsParametersData.ValidDimension(name, value.Number))
                throw new ScriptRuntimeException("GetTextBoundsParams dimension is invalid.");
            var next = (float)value.Number;
            if (before.Number == next) return DynValue.Nil;
            if (name == "Size") data.Size = next;
            else data.Width = next;
        }
        node.TextBoundsParameters = data;
        NotifyPropertyChanged(node, name, GetTextBoundsProperty(node, name));
        return DynValue.Nil;
    }
}

using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private static bool IsLocalRichTextMember(SceneNode node,string name)=>node.Type is ("TextLabel" or "TextButton" or "TextBox") &&
        (name.Equals("RichText",StringComparison.OrdinalIgnoreCase)||name.Equals("ContentText",StringComparison.OrdinalIgnoreCase));

    private string LocalContentText(SceneNode node,string text)=>node.GuiRichText && (node.Type!="TextBox"||!focusedTextBoxIds.Contains(node.Id))?LocalRichText.Parse(text).Text:text;

    private DynValue GetLocalRichText(SceneNode node,string name)
    {
        if(name.Equals("RichText",StringComparison.OrdinalIgnoreCase))return DynValue.NewBoolean(node.GuiRichText);
        var text=instances.TryGetValue(node.Id,out var instance)?instance.Get("Text").CastToString()??node.Text:node.Text;
        return DynValue.NewString(LocalContentText(node,text));
    }

    private DynValue SetLocalRichText(SceneNode node,string name,DynValue value)
    {
        if(!instances.ContainsKey(node.Id))throw new ScriptRuntimeException("Text GUI object is no longer live.");
        if(!name.Equals("RichText",StringComparison.OrdinalIgnoreCase))throw new ScriptRuntimeException("ContentText is read-only.");
        if(value.Type!=DataType.Boolean)throw new ScriptRuntimeException("RichText requires a boolean.");
        if(node.GuiRichText==value.Boolean)return DynValue.Nil;
        var previous=GetLocalRichText(node,"ContentText").String;
        node.GuiRichText=value.Boolean;
        NotifyPropertyChanged(node,"RichText",value);
        var next=GetLocalRichText(node,"ContentText");
        if(previous!=next.String)NotifyPropertyChanged(node,"ContentText",next);
        return DynValue.Nil;
    }
}

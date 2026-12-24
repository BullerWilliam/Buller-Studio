using System.Globalization;

namespace BullerStudio.Models;

public sealed class LocalChatWindowData
{
    public static readonly string[] Properties=["Target","FontFace","ShowAvatars","UseDefaultFont"];
    public string TargetId {get;set;}=string.Empty;
    public bool ShowAvatars {get;set;}
    public bool UseDefaultFont {get;set;}=true;
    public static string? Property(SceneNode node,string name)=>node.Type=="TextChannelWindow"
        ?Properties.FirstOrDefault(p=>p.Equals(name,StringComparison.OrdinalIgnoreCase)):null;
    public static bool AcceptedChild(SceneNode node)=>node.Children.Count==0&&node.Type is "UICorner" or "UIAspectRatioConstraint" or "UISizeConstraint" or "Script" or "LocalScript" or "ModuleScript";
    public static LocalFontFaceData EffectiveFont(SceneNode window)=>window.LocalChatWindow?.UseDefaultFont==false
        ?window.GuiFontFace??new():new();
    public static string DisplayText(LocalChatRow row,bool showAvatars)
    {
        if(row.Sender.Length==0)return row.Text;
        var badge=showAvatars?$"[{StringInfo.GetNextTextElement(row.Sender)}] ":string.Empty;
        return $"{badge}{row.Sender}: {row.Text}";
    }
}

public sealed record LocalChatRow(string Sender,string Text,long Sequence);

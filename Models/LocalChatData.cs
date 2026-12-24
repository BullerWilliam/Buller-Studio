using System.Text;

namespace BullerStudio.Models;

public sealed class LocalChatData
{
    public static readonly string[] Modes=["StartsWith","Exact","WholeWord"];
    public static readonly string[] Statuses=["Unknown","Success","Sending","TextFilterFailed","Floodchecked","InvalidPrivacySettings","InvalidTextChannelPermissions","MessageTooLong","ModerationTimeout"];
    public static readonly string[] CommandProperties=["Enabled","AutocompleteVisible","DeliverMessage","PrimaryAlias","SecondaryAlias","MatchMode"];
    public bool Enabled {get;set;}=true;
    public bool AutocompleteVisible {get;set;}=true;
    public bool DeliverMessage {get;set;}
    public string PrimaryAlias {get;set;}=string.Empty;
    public string SecondaryAlias {get;set;}=string.Empty;
    public string MatchMode {get;set;}="StartsWith";
    public static bool IsChatNode(SceneNode? node)=>node?.Type is "TextChatCommand" or "TextChannel" or "TextSource" or "TextChatService";
    public static string[] Properties(SceneNode node)=>node.Type switch {"TextChatCommand"=>CommandProperties,"TextSource"=>["UserId","CanSend"],_=>[]};
    public static bool CanParent(SceneNode source,string? parentType)=>source.Type switch
    {
        "TextChatCommand"=>source.Children.Count==0&&parentType is "Folder" or "TextChannel" or "TextChatService",
        "TextChannel"=>parentType is "Folder" or "TextChatService"&&source.Children.All(c=>CanParent(c,"TextChannel")),
        "TextSource"=>source.Children.Count==0&&parentType=="TextChannel",
        "Folder"=>parentType is "TextChatService" or "TextChannel" or "Folder"&&source.Children.All(c=>CanParent(c,"Folder")),
        _=>false
    };
    public bool GetBoolean(string name)=>name switch {"Enabled"=>Enabled,"AutocompleteVisible"=>AutocompleteVisible,"DeliverMessage"=>DeliverMessage,_=>false};
    public string GetString(string name)=>name switch {"PrimaryAlias"=>PrimaryAlias,"SecondaryAlias"=>SecondaryAlias,"MatchMode"=>MatchMode,_=>string.Empty};
    public void SetBoolean(string name,bool value)
    {if(name=="Enabled")Enabled=value;else if(name=="AutocompleteVisible")AutocompleteVisible=value;else if(name=="DeliverMessage")DeliverMessage=value;}
    public void SetString(string name,string value)
    {if(name=="PrimaryAlias")PrimaryAlias=value;else if(name=="SecondaryAlias")SecondaryAlias=value;else if(name=="MatchMode")MatchMode=value;}
    public string? Match(string message)
    {
        if(!Enabled)return null;
        foreach(var alias in new[]{PrimaryAlias,SecondaryAlias})
        {
            if(alias.Length==0)continue;
            if(MatchMode=="StartsWith"&&message.StartsWith(alias,StringComparison.OrdinalIgnoreCase)&&(message.Length==alias.Length||message[alias.Length]==' '))return alias;
            if(Encoding.UTF8.GetByteCount(alias)<2)continue;
            if(MatchMode=="Exact"&&message.Equals(alias,StringComparison.OrdinalIgnoreCase))return alias;
            if(MatchMode=="WholeWord")
            {
                for(int start=0;start<=message.Length-alias.Length;)
                {
                    int found=message.IndexOf(alias,start,StringComparison.OrdinalIgnoreCase);
                    if(found<0)break;
                    int end=found+alias.Length;
                    if((found==0||char.IsWhiteSpace(message[found-1]))&&(end==message.Length||char.IsWhiteSpace(message[end])||char.IsPunctuation(message[end])))return alias;
                    start=found+1;
                }
            }
        }
        return null;
    }
}

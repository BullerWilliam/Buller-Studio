using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private DynValue GetLocalChatWindowProperty(SceneNode node,string property)
    {
        var data=node.LocalChatWindow??new();
        return property switch
        {
            "Target"=>FindNode(data.TargetId) is {Type:"TextChannel"} channel&&instances.TryGetValue(channel.Id,out var table)&&IsLiveInstance(channel,table)?DynValue.NewTable(table):DynValue.Nil,
            "FontFace"=>MakeChatFont(node.GuiFontFace??new()),
            "ShowAvatars"=>DynValue.NewBoolean(data.ShowAvatars),
            _=>DynValue.NewBoolean(data.UseDefaultFont)
        };
    }
    private DynValue SetLocalChatWindowProperty(SceneNode node,string property,DynValue value)
    {
        if(!instances.TryGetValue(node.Id,out var table)||!IsLiveInstance(node,table))throw new ScriptRuntimeException("The chat window is no longer live.");
        var data=node.LocalChatWindow??new();
        if(property=="Target")
        {
            var target=ReadNodeArgument(value);
            if(value.Type!=DataType.Nil&&(target is not {Type:"TextChannel"}||!instances.TryGetValue(target.Id,out var targetTable)||!IsLiveInstance(target,targetTable)))
                throw new ScriptRuntimeException("Expected a live TextChannel or nil.");
            var id=target?.Id??string.Empty;
            if(data.TargetId==id)return DynValue.Nil;
            data.TargetId=id;
        }
        else if(property=="FontFace")
        {
            if(value.Type!=DataType.Table||!chatFonts.TryGetValue(value.Table,out var font)||!LocalTextFontMap.TryNativeFont(font.Data,out _,out _,out _))
                throw new ScriptRuntimeException("Expected a Font with a supported local typeface.");
            if((node.GuiFontFace??new())==font.Data)return DynValue.Nil;
            node.GuiFontFace=font.Data;
            node.GuiFontLegacyName=LocalTextFontMap.LegacyNameFor(font.Data,node.GuiFontLegacyName);
        }
        else
        {
            if(value.Type!=DataType.Boolean)throw new ScriptRuntimeException("Expected a boolean.");
            if(property=="ShowAvatars")
            {if(data.ShowAvatars==value.Boolean)return DynValue.Nil;data.ShowAvatars=value.Boolean;}
            else
            {if(data.UseDefaultFont==value.Boolean)return DynValue.Nil;data.UseDefaultFont=value.Boolean;}
        }
        node.LocalChatWindow=data;
        NotifyPropertyChanged(node,property,GetLocalChatWindowProperty(node,property));
        return DynValue.Nil;
    }
    private void RecordLocalChatWindowMessage(SceneNode channel,string sender,string text)
    {
        var changed=LocalChatWindowHistory.Record(project,channel,sender,text).ToHashSet(StringComparer.Ordinal);
        foreach(var window in KnownNodes().Where(n=>n.Type=="TextChannelWindow"&&n.LocalChatWindow is {} data&&changed.Contains(data.TargetId)).ToArray())
            if(IsAttached(window))propertyChanged?.Invoke(window,"LocalChatHistory",DynValue.Nil);
    }
}

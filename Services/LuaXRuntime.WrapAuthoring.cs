using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private void InstallLocalWrapEnums(Table enums)
    {
        var items=new Table(script);
        foreach(var value in LocalWrapData.AutoSkins)items.Set(value,DynValue.NewString(value));
        enums.Set("WrapLayerAutoSkin",DynValue.NewTable(items));
    }
    private static string? LocalWrapProperty(SceneNode node,string name)=>LocalWrapData.IsWrap(node)
        ?LocalWrapData.Properties(node).FirstOrDefault(candidate=>candidate.Equals(name,StringComparison.OrdinalIgnoreCase)):null;
    private DynValue GetLocalWrapProperty(SceneNode node,string name)
    {
        var data=node.LocalWrap??new LocalWrapData();
        if(LocalWrapData.UriFields.Contains(name))
        {
            var uri=data.GetUri(name);
            return name.EndsWith("Content",StringComparison.Ordinal)?MakeUriContent(uri):DynValue.NewString(uri);
        }
        if(LocalWrapData.Frames.Contains(name))return MakeCFrame(data.Frame(name));
        if(LocalWrapData.WorldFrames.Contains(name))
        {
            if(FindParentNode(node) is not {Type:"MeshPart"} parent||!TryReadLiveAttachmentFrame(parent,out var frame)
                ||!CFrameDirection.TryCompose(frame,data.Frame(name[..^5]),false,out var world))return DynValue.Nil;
            return MakeCFrame(world);
        }
        return name switch {"Enabled"=>DynValue.NewBoolean(data.Enabled),"AutoSkin"=>DynValue.NewString(data.AutoSkin),_=>DynValue.NewNumber(data.Number(name))};
    }
    private DynValue SetLocalWrapProperty(SceneNode node,string name,DynValue value)
    {
        if(!instances.ContainsKey(node.Id))return DynValue.Nil;
        var data=node.LocalWrap??new LocalWrapData();
        if(LocalWrapData.WorldFrames.Contains(name))throw new ScriptRuntimeException("World cage origin is read-only.");
        if(LocalWrapData.UriFields.Contains(name))
        {
            string uri;
            if(name.EndsWith("Content",StringComparison.Ordinal))
            {
                if(value.Type!=DataType.Table||!uriContents.TryGetValue(value.Table,out var content))throw new ScriptRuntimeException("Expected URI or empty Content.");
                uri=content.Uri;
            }
            else
            {
                if(value.Type!=DataType.String||!CharacterMeshData.IsUri(value.String))throw new ScriptRuntimeException("Expected a valid mesh URI.");
                uri=value.String;
            }
            if(data.GetUri(name)==uri)return DynValue.Nil;
            data.SetUri(name,uri);node.LocalWrap=data;
            var key=LocalWrapData.UriKey(name);
            if(key.EndsWith("Id",StringComparison.Ordinal))
            {
                NotifyPropertyChanged(node,key,GetLocalWrapProperty(node,key));
                var alias=key[..^2]+"Content";NotifyPropertyChanged(node,alias,GetLocalWrapProperty(node,alias));
            }
            else NotifyPropertyChanged(node,name,GetLocalWrapProperty(node,name));
            return DynValue.Nil;
        }
        if(LocalWrapData.Frames.Contains(name))
        {
            if(!IsTypedValue(value,"CFrame")||!cframeComponents.TryGetValue(value.Table,out var frame)||!CFrameDirection.IsRigid(frame))throw new ScriptRuntimeException("Expected finite rigid CFrame.");
            if(data.Frame(name).SequenceEqual(frame))return DynValue.Nil;
            data.SetFrame(name,frame);
        }
        else if(name=="Enabled")
        {
            if(value.Type!=DataType.Boolean)throw new ScriptRuntimeException("Expected boolean.");
            if(data.Enabled==value.Boolean)return DynValue.Nil;data.Enabled=value.Boolean;
        }
        else if(name=="AutoSkin")
        {
            if(value.Type!=DataType.String||!LocalWrapData.AutoSkins.Contains(value.String))throw new ScriptRuntimeException("Expected WrapLayerAutoSkin.");
            if(data.AutoSkin==value.String)return DynValue.Nil;data.AutoSkin=value.String;
        }
        else
        {
            var previous=data.Number(name);
            if(value.Type!=DataType.Number||!data.TrySetNumber(name,value.Number))throw new ScriptRuntimeException("Invalid wrap number.");
            if(previous==data.Number(name))return DynValue.Nil;
        }
        node.LocalWrap=data;NotifyPropertyChanged(node,name,GetLocalWrapProperty(node,name));return DynValue.Nil;
    }
}

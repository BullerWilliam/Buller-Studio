using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private static bool IsNavigationProperty(SceneNode n,string name) => n.Type == "NavigationLink" && name is "Bidirectional" or "EndAttachment" or "Label" or "StartAttachment" or "TraversalType";

    private DynValue GetNavigationProperty(SceneNode n,string name)
    {
        var d=n.NavigationLink??=new NavigationLinkData();
        if (d.StartAttachment.Length>0 && FindNode(d.StartAttachment) is not {Type:"Attachment"}) d.StartAttachment=string.Empty;
        if (d.EndAttachment.Length>0 && FindNode(d.EndAttachment) is not {Type:"Attachment"}) d.EndAttachment=string.Empty;
        return name switch { "Bidirectional"=>DynValue.NewBoolean(d.Bidirectional), "EndAttachment"=>GetAttachmentReferenceValue(d.EndAttachment), "Label"=>DynValue.NewString(d.Label), "StartAttachment"=>GetAttachmentReferenceValue(d.StartAttachment), "TraversalType"=>DynValue.NewString(d.TraversalType), _=>DynValue.Nil };
    }

    private DynValue SetNavigationProperty(SceneNode n,string name,DynValue value)
    {
        if(!instances.TryGetValue(n.Id,out var live)||!IsLiveInstance(n,live))throw new ScriptRuntimeException("NavigationLink is no longer live.");
        var d=n.NavigationLink??=new NavigationLinkData();
        switch(name)
        {
            case "Bidirectional" when value.Type==DataType.Boolean: if(d.Bidirectional==value.Boolean)return DynValue.Nil; d.Bidirectional=value.Boolean; break;
            case "Label" when value.Type==DataType.String && value.String.Length<=64: if(d.Label==value.String)return DynValue.Nil; d.Label=value.String; break;
            case "TraversalType" when value.Type==DataType.String && value.String.Length<=64: if(d.TraversalType==value.String)return DynValue.Nil; d.TraversalType=value.String; break;
            case "StartAttachment": case "EndAttachment":
                if (value.Type==DataType.Nil)
                {
                    if(name=="StartAttachment"&&d.StartAttachment.Length==0 || name=="EndAttachment"&&d.EndAttachment.Length==0)return DynValue.Nil;
                    if(name=="StartAttachment")d.StartAttachment=string.Empty;else d.EndAttachment=string.Empty; break;
                }
                var target=ReadLiveInstance(value); if(target is not {Type:"Attachment"} || !instances.TryGetValue(target.Id,out var targetInstance) || !IsLiveInstance(target,targetInstance) || !IsAttached(target))throw new ScriptRuntimeException("NavigationLink attachments must reference live attached Attachment instances.");
                var id=target.Id; if(name=="StartAttachment"&&d.StartAttachment==id || name=="EndAttachment"&&d.EndAttachment==id)return DynValue.Nil; if(name=="StartAttachment")d.StartAttachment=id;else d.EndAttachment=id; break;
            default: throw new ScriptRuntimeException("Invalid NavigationLink property value.");
        }
        NotifyPropertyChanged(n,name,GetNavigationProperty(n,name)); return DynValue.Nil;
    }

    private void ClearNavigationLinkTargets(IReadOnlySet<string> removedIds)
    {
        foreach(var n in KnownNodes().Where(node=>node.Type=="NavigationLink"&&!removedIds.Contains(node.Id)&&node.NavigationLink is not null).ToArray())
        {
            if(!instances.TryGetValue(n.Id,out var instance)||!IsLiveInstance(n,instance))continue;
            var d=n.NavigationLink!;
            if(removedIds.Contains(d.StartAttachment)){d.StartAttachment=string.Empty;NotifyPropertyChanged(n,"StartAttachment",DynValue.Nil);}
            if(instances.ContainsKey(n.Id)&&removedIds.Contains(d.EndAttachment)){d.EndAttachment=string.Empty;NotifyPropertyChanged(n,"EndAttachment",DynValue.Nil);}
        }
    }

}

using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private static string? LocalAccoutrementProperty(SceneNode node,string name)=>LocalAccoutrementData.IsAccoutrement(node)
        ?LocalAccoutrementData.Properties(node).FirstOrDefault(p=>p.Equals(name,StringComparison.OrdinalIgnoreCase)):null;
    private DynValue GetLocalAccoutrementProperty(SceneNode node,string name)
    {
        var data=node.LocalAccoutrement??new LocalAccoutrementData();
        return name switch {"AccessoryType"=>DynValue.NewString(data.AccessoryType),"AttachmentPoint"=>MakeCFrame([..data.Frame]),_=>VectorValue(LocalAccoutrementData.Vector(data.Frame,name))};
    }
    private DynValue SetLocalAccoutrementProperty(SceneNode node,string name,DynValue value)
    {
        if(!instances.ContainsKey(node.Id))return DynValue.Nil;
        var data=node.LocalAccoutrement??new LocalAccoutrementData();
        if(name=="AccessoryType")
        {
            if(value.Type!=DataType.String||!AvatarDescriptionPartData.AccessoryTypes.Contains(value.String))throw new ScriptRuntimeException("Expected AccessoryType.");
            if(data.AccessoryType==value.String)return DynValue.Nil;
            data.AccessoryType=value.String;node.LocalAccoutrement=data;NotifyPropertyChanged(node,name,value);return DynValue.Nil;
        }
        float[] previous=[..data.Frame];
        if(name=="AttachmentPoint")
        {
            if(!IsTypedValue(value,"CFrame")||!cframeComponents.TryGetValue(value.Table,out var frame)||!CFrameDirection.IsRigid(frame))throw new ScriptRuntimeException("Expected finite rigid AttachmentPoint.");
            data.Frame=[..frame];
        }
        else if(!TryReadVector3(value,out var vector)||!data.TrySetVector(name,VectorArray(vector)))throw new ScriptRuntimeException("Invalid attachment axis or position.");
        if(previous.SequenceEqual(data.Frame))return DynValue.Nil;
        node.LocalAccoutrement=data;
        NotifyPropertyChanged(node,"AttachmentPoint",GetLocalAccoutrementProperty(node,"AttachmentPoint"));
        foreach(var alias in LocalAccoutrementData.CommonProperties.Where(p=>p!="AttachmentPoint"))
            if(!LocalAccoutrementData.Vector(previous,alias).SequenceEqual(LocalAccoutrementData.Vector(data.Frame,alias)))
                NotifyPropertyChanged(node,alias,GetLocalAccoutrementProperty(node,alias));
        return DynValue.Nil;
    }
    private DynValue AddLocalHumanoidAccessory(SceneNode humanoid,CallbackArguments args)
    {
        int i=GetInstanceMethodArgumentIndex(humanoid,args);
        if(args.Count!=i+1||ReadLiveInstance(args[i]) is not {Type:"Accessory" or "Hat"} accessory)
            throw new ScriptRuntimeException("Expected a live Accessory.");
        if(FindParentNode(humanoid) is not {Type:"Model"} character||!instances.TryGetValue(character.Id,out var characterTable))
            throw new ScriptRuntimeException("Humanoid requires a character Model.");
        string Name(SceneNode node)=>ReadPendingAnimationString(node,"Name",node.Name);
        var handle=accessory.Children.FirstOrDefault(c=>IsBasePart(c)&&Name(c)=="Handle");
        SceneNode? body=null;float[]? handleOffset=null;float[]? bodyOffset=null;float[]? desired=null;
        if(handle is not null)
        {
            foreach(var source in handle.Children.Where(c=>c.Type=="Attachment"))
            {
                foreach(var part in character.Children.Where(IsBasePart))
                {
                    var target=part.Children.FirstOrDefault(c=>c.Type=="Attachment"&&Name(c)==Name(source));
                    if(target is null||!TryReadLiveAttachmentFrame(source,out var a)||!TryReadLiveAttachmentFrame(target,out var b)
                        ||!TryReadLiveAttachmentFrame(part,out var parent)||!CFrameDirection.TryCompose(parent,b,false,out var world)
                        ||!CFrameDirection.TryInverse(a,out var inverse)||!CFrameDirection.TryCompose(world,inverse,false,out var aligned))continue;
                    body=part;handleOffset=a;bodyOffset=b;desired=aligned;break;
                }
                if(body is not null)break;
            }
        }
        if(!ReferenceEquals(FindParentNode(accessory),character)&&!TrySetParent(accessory,DynValue.NewTable(characterTable)))
            throw new ScriptRuntimeException("Could not parent accessory to character.");
        if(handle is null||!instances.ContainsKey(accessory.Id)||!instances.ContainsKey(handle.Id))return DynValue.Nil;
        var generated=handle.Children.Where(c=>c.Type=="Weld"&&c.LocalAccessoryWeld).ToArray();
        if(body is null||desired is null||handleOffset is null||bodyOffset is null)
        {
            foreach(var old in generated)DestroyInstance(old);
            return DynValue.Nil;
        }
        var existing=generated.FirstOrDefault(c=>c.Part0==body.Id&&c.Part1==handle.Id);
        foreach(var old in generated.Where(c=>!ReferenceEquals(c,existing)))DestroyInstance(old);
        SetBasePartCFrame(handle,MakeCFrame(desired));
        if(!instances.ContainsKey(handle.Id)||!instances.ContainsKey(body.Id)||!TryReadLiveAttachmentFrame(handle,out var actual)||actual.Zip(desired,(a,b)=>Math.Abs(a-b)).Any(delta=>delta>.0002f))return DynValue.Nil;
        var joint=existing??new SceneNode{Type="Weld",Name="AccessoryWeld",Enabled=true,Part0=body.Id,Part1=handle.Id,LocalAccessoryWeld=true};
        joint.Enabled=true;
        joint.Part0OffsetPosition=bodyOffset[..3];joint.Part0OffsetRotation=PivotToMath.Degrees(bodyOffset);
        joint.Part1OffsetPosition=handleOffset[..3];joint.Part1OffsetRotation=PivotToMath.Degrees(handleOffset);
        if(existing is null)
        {
            createdNodes[joint.Id]=joint;
            instances[joint.Id]=CreateInstance(joint);
            if(!TrySetParent(joint,DynValue.NewTable(instances[handle.Id])))DestroyInstance(joint);
        }
        else if(instances.TryGetValue(joint.Id,out var table))
        {
            table.Set("Enabled",DynValue.True);
            table.Set("Part0OffsetPosition",VectorValue(joint.Part0OffsetPosition));
            table.Set("Part0OffsetRotation",VectorValue(joint.Part0OffsetRotation));
            table.Set("Part1OffsetPosition",VectorValue(joint.Part1OffsetPosition));
            table.Set("Part1OffsetRotation",VectorValue(joint.Part1OffsetRotation));
        }
        return DynValue.Nil;
    }
}

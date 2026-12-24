using System.Numerics;
using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private void InstallLocalDragEnums(Table table)
    {
        foreach(var (name,values) in LocalDragDetectorData.Enums)
        {
            var items=new Table(script);
            foreach(var value in values)items.Set(value,DynValue.NewString(value));
            table.Set("DragDetector"+name, DynValue.NewTable(items));
        }
    }
    private static string? LocalDragProperty(SceneNode node,string name)=>LocalDragDetectorData.IsDrag(node)?LocalDragDetectorData.Properties.FirstOrDefault(p=>p.Equals(name,StringComparison.OrdinalIgnoreCase)):null;
    private void InstallLocalDragDetector(SceneNode node,Table instance)
    {
        instance.Set("GetReferenceFrame",DynValue.NewCallback((_,args)=>
            args.Count==GetInstanceMethodArgumentIndex(node,args)?MakeCFrame(GetDragReferenceFrame(node)):DynValue.Nil));
    }
    private float[] GetDragReferenceFrame(SceneNode node)
    {
        var reference=FindNode(node.LocalDragDetector?.ReferenceId??string.Empty);
        if(reference is not null&&instances.ContainsKey(reference.Id))
        {
            if(SceneNodeTypes.IsAttachment(reference)&&TryGetAttachmentWorldFrame(reference,out var world))return world;
            if(SceneNodeTypes.IsModel(reference)&&SceneModelService.TryGetPivotFrame(reference,out var model))return model;
            if((IsBasePart(reference)||reference.Type=="Camera")&&TryReadLiveAttachmentFrame(reference,out var frame))return frame;
        }
        if(FindParentNode(node) is {} parent)
        {
            if(SceneNodeTypes.IsModel(parent)&&SceneModelService.TryGetPivotFrame(parent,out var model))return model;
            if(IsBasePart(parent)&&TryReadLiveAttachmentFrame(parent,out var frame))return frame;
        }
        return SceneNode.IdentityCFrame();
    }
    private DynValue GetLocalDragProperty(SceneNode node,string name)
    {
        var data=node.LocalDragDetector??new LocalDragDetectorData();
        if(name=="ReferenceInstance")
            return FindNode(data.ReferenceId) is {} target&&instances.TryGetValue(target.Id,out var reference)&&IsLiveInstance(target,reference)?DynValue.NewTable(reference):DynValue.Nil;
        if(name=="DragFrame")return MakeCFrame([..data.DragFrame]);
        if(LocalDragDetectorData.BooleanFields.Contains(name))return DynValue.NewBoolean(data.GetBool(name));
        if(LocalDragDetectorData.NumericFields.Contains(name))return DynValue.NewNumber(data.GetNumber(name));
        if(LocalDragDetectorData.VectorFields.Contains(name))
        {
            if(!name.StartsWith("World",StringComparison.Ordinal))return VectorValue(data.GetVector(name));
            var v=data.GetVector(name[5..]);return CFrameDirection.TryToWorld(GetDragReferenceFrame(node),new Vector3(v[0],v[1],v[2]),out var world)?VectorValue(VectorArray(world)):DynValue.Nil;
        }
        var text=data.GetText(name);
        return name.EndsWith("Content",StringComparison.Ordinal)?MakeUriContent(text):DynValue.NewString(text);
    }
    private DynValue SetLocalDragProperty(SceneNode node,string name,DynValue value)
    {
        if(!instances.ContainsKey(node.Id))return DynValue.Nil;
        var data=node.LocalDragDetector??new LocalDragDetectorData();
        if(name=="ReferenceInstance")
        {
            var reference=value.IsNil()?null:ReadLiveInstance(value);
            if(!value.IsNil()&&reference is null)throw new ScriptRuntimeException("Expected live Instance or nil.");
            if(data.ReferenceId==(reference?.Id??string.Empty))return DynValue.Nil;
            data.ReferenceId=reference?.Id??string.Empty;
        }
        else if(name=="DragFrame")
        {
            if(!IsTypedValue(value,"CFrame")||!cframeComponents.TryGetValue(value.Table,out var frame)||!CFrameDirection.IsRigid(frame))throw new ScriptRuntimeException("Expected rigid CFrame.");
            if(data.DragFrame.SequenceEqual(frame))return DynValue.Nil;data.DragFrame=[..frame];
        }
        else if(LocalDragDetectorData.BooleanFields.Contains(name))
        {
            if(value.Type!=DataType.Boolean)throw new ScriptRuntimeException("Expected boolean.");
            if(data.GetBool(name)==value.Boolean)return DynValue.Nil;data.Booleans[name]=value.Boolean;
        }
        else if(LocalDragDetectorData.NumericFields.Contains(name))
        {
            var prior=data.GetNumber(name);
            if(value.Type!=DataType.Number||!data.TrySetNumber(name,value.Number))throw new ScriptRuntimeException("Expected finite number.");
            if(prior==data.GetNumber(name))return DynValue.Nil;
        }
        else if(LocalDragDetectorData.VectorFields.Contains(name))
        {
            if(!TryReadVector3(value,out var vector))throw new ScriptRuntimeException("Invalid drag vector.");
            var fieldName=name;
            if(name.StartsWith("World",StringComparison.Ordinal))
            {
                if(!CFrameDirection.TryToObjectRigid(GetDragReferenceFrame(node),vector,false,out vector))throw new ScriptRuntimeException("Invalid world drag axis.");
                fieldName=name[5..];
            }
            var prior=data.GetVector(fieldName);
            var priorAxis=data.GetVector("Axis");var priorSecondary=data.GetVector("SecondaryAxis");var priorOrientation=data.GetVector("Orientation");
            if(!data.TrySetVector(fieldName,VectorArray(vector)))throw new ScriptRuntimeException("Invalid drag vector.");
            if(fieldName is "Axis" or "SecondaryAxis" or "Orientation")
            {
                node.LocalDragDetector=data;
                static bool Changed(float[] a,float[] b)=>a.Zip(b,(x,y)=>Math.Abs(x-y)).Any(d=>d>.00001f);
                if(Changed(priorAxis,data.GetVector("Axis")))
                {
                    NotifyPropertyChanged(node,"Axis",GetLocalDragProperty(node,"Axis"));NotifyPropertyChanged(node,"WorldAxis",GetLocalDragProperty(node,"WorldAxis"));
                }
                if(Changed(priorSecondary,data.GetVector("SecondaryAxis")))
                {
                    NotifyPropertyChanged(node,"SecondaryAxis",GetLocalDragProperty(node,"SecondaryAxis"));NotifyPropertyChanged(node,"WorldSecondaryAxis",GetLocalDragProperty(node,"WorldSecondaryAxis"));
                }
                if(Changed(priorOrientation,data.GetVector("Orientation")))NotifyPropertyChanged(node,"Orientation",GetLocalDragProperty(node,"Orientation"));
                return DynValue.Nil;
            }
            if(prior.SequenceEqual(data.GetVector(fieldName)))return DynValue.Nil;
        }
        else if(LocalDragDetectorData.UriFields.Contains(name))
        {
            string uri;
            if(name.EndsWith("Content",StringComparison.Ordinal))
            {
                if(value.Type!=DataType.Table||!uriContents.TryGetValue(value.Table,out var content))throw new ScriptRuntimeException("Expected URI or empty Content.");
                uri=content.Uri;
            }
            else
            {
                if(value.Type!=DataType.String||!CharacterMeshData.IsUri(value.String))throw new ScriptRuntimeException("Expected valid URI.");
                uri=value.String;
            }
            if(data.GetText(name)==uri)return DynValue.Nil;
            var key=LocalDragDetectorData.UriKey(name);data.Text[key]=uri;node.LocalDragDetector=data;
            NotifyPropertyChanged(node,key,GetLocalDragProperty(node,key));NotifyPropertyChanged(node,key+"Content",GetLocalDragProperty(node,key+"Content"));return DynValue.Nil;
        }
        else
        {
            if(value.Type!=DataType.String||!(LocalDragDetectorData.Enums.TryGetValue(name,out var choices)?choices.Contains(value.String):SupportedKeyCodes.Contains(value.String)))throw new ScriptRuntimeException("Invalid drag enum.");
            if(data.GetText(name)==value.String)return DynValue.Nil;data.Text[name]=value.String;
        }
        node.LocalDragDetector=data;NotifyPropertyChanged(node,name,GetLocalDragProperty(node,name));return DynValue.Nil;
    }
}

using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private static string? LocalRigDescriptionProperty(SceneNode node,string name)=>LocalRigDescriptionData.IsRig(node)
        ?LocalRigDescriptionData.PropertiesFor(node).FirstOrDefault(field=>field.Equals(name,StringComparison.OrdinalIgnoreCase)):null;
    private DynValue GetLocalRigDescriptionProperty(SceneNode node,string name)
    {
        var data=node.LocalRigDescription??new LocalRigDescriptionData();
        if(LocalRigDescriptionData.JointsFor(node).Contains(name))return GetObjectValueReference(data.Ref(name));
        if(name=="Side")return DynValue.NewString(data.Side);
        if(LocalRigDescriptionData.IsFrame(name))return MakeCFrame(data.Frame(name));
        if(LocalRigDescriptionData.IsVector(name))return VectorValue(data.Vector(name));
        return DynValue.NewNumber(data.Size(name));
    }
    private DynValue SetLocalRigDescriptionProperty(SceneNode node,string name,DynValue value)
    {
        if(!instances.ContainsKey(node.Id))return DynValue.Nil;
        var data=node.LocalRigDescription??new LocalRigDescriptionData();
        if(LocalRigDescriptionData.JointsFor(node).Contains(name))
        {
            var joint=value.IsNil()?null:ReadLiveInstance(value);
            if(!value.IsNil()&&!LocalRigDescriptionData.ValidJoint(joint))throw new ScriptRuntimeException("Expected live Motor6D, AnimationConstraint, Bone, or nil.");
            var id=joint?.Id??string.Empty;
            if(data.Ref(name)==id)return DynValue.Nil;
            data.ReferenceIds[name]=id;
        }
        else if(name=="Side")
        {
            if(value.Type!=DataType.String||!LocalRigDescriptionData.Sides.Contains(value.String))throw new ScriptRuntimeException("Expected DigitsRigDescriptionSide.");
            if(data.Side==value.String)return DynValue.Nil;data.Side=value.String;
        }
        else if(LocalRigDescriptionData.IsFrame(name))
        {
            if(!IsTypedValue(value,"CFrame")||!cframeComponents.TryGetValue(value.Table,out var frame)||!CFrameDirection.IsRigid(frame))throw new ScriptRuntimeException("Expected finite rigid CFrame.");
            if(data.Frame(name).SequenceEqual(frame))return DynValue.Nil;data.Frames[name]=[..frame];
        }
        else if(LocalRigDescriptionData.IsVector(name))
        {
            if(!TryReadVector3(value,out var vector))throw new ScriptRuntimeException("Expected finite Vector3 rotation range.");
            var next=VectorArray(vector);if(data.Vector(name).SequenceEqual(next))return DynValue.Nil;data.Vectors[name]=next;
        }
        else
        {
            var before=data.Size(name);
            if(value.Type!=DataType.Number||!data.TrySetSize(name,value.Number))throw new ScriptRuntimeException("Expected finite nonnegative joint diameter.");
            if(before==data.Size(name))return DynValue.Nil;
        }
        node.LocalRigDescription=data;NotifyPropertyChanged(node,name,GetLocalRigDescriptionProperty(node,name));return DynValue.Nil;
    }
    private void InstallLocalDigitsEnums(Table enums)
    {
        var items=new Table(script);
        foreach(var side in LocalRigDescriptionData.Sides)items.Set(side,DynValue.NewString(side));
        enums.Set("DigitsRigDescriptionSide",DynValue.NewTable(items));
    }
    private void InstallLocalRigDescriptionMethods(SceneNode node,Table instance)
    {
        foreach(var method in LocalRigDescriptionData.Methods)
            instance.Set(method,DynValue.NewCallback((_,args)=>
            {
                if(!IsLiveInstance(node,instance))return DynValue.Nil;
                int index=GetInstanceMethodArgumentIndex(node,args);
                if(method=="GetJointFromName")
                {
                    if(args.Count!=index+1||args[index].Type!=DataType.String)throw new ScriptRuntimeException("Expected joint name.");
                    return LocalRigDescriptionData.JointName(args[index].String) is {} name?GetObjectValueReference(node.LocalRigDescription?.Ref(name)??string.Empty):DynValue.Nil;
                }
                if(args.Count!=index)throw new ScriptRuntimeException("Expected no arguments.");
                var names=method switch {"GetR6JointNames"=>LocalRigDescriptionData.R6,"GetR15JointNames"=>LocalRigDescriptionData.R15,_=>LocalRigDescriptionData.Joints};
                var table=new Table(script);
                for(int i=0;i<names.Length;i++)table.Set(i+1,DynValue.NewString(names[i]));
                return DynValue.NewTable(table);
            }));
    }
}

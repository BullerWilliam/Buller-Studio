using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private static readonly Dictionary<string,string> LocalR15LimbNames=new(StringComparer.Ordinal)
    {
        ["Head"]="Head",["UpperTorso"]="Torso",["LowerTorso"]="Torso",
        ["LeftFoot"]="LeftLeg",["LeftLowerLeg"]="LeftLeg",["LeftUpperLeg"]="LeftLeg",
        ["RightFoot"]="RightLeg",["RightLowerLeg"]="RightLeg",["RightUpperLeg"]="RightLeg",
        ["LeftHand"]="LeftArm",["LeftLowerArm"]="LeftArm",["LeftUpperArm"]="LeftArm",
        ["RightHand"]="RightArm",["RightLowerArm"]="RightArm",["RightUpperArm"]="RightArm",
        ["HumanoidRootPart"]="Unknown"
    };
    private static readonly Dictionary<string,string> LocalR6LimbNames=new(StringComparer.Ordinal)
    {
        ["Torso"]="Torso",["Left Arm"]="LeftArm",["Right Arm"]="RightArm",["Left Leg"]="LeftLeg",["Right Leg"]="RightLeg"
    };

    private void InstallLocalHumanoidLimbEnums(Table enums)
    {
        foreach(var (name,values) in new (string,IEnumerable<string>)[]
        {
            ("Limb",["Head","Torso","LeftArm","RightArm","LeftLeg","RightLeg","Unknown"]),
            ("BodyPartR15",LocalR15LimbNames.Keys.Where(key=>key!="HumanoidRootPart").Concat(["RootPart","Unknown"]))
        })
        {
            var value=new Table(script);
            foreach(var item in values)value.Set(item,DynValue.NewString(item));
            value.ReadOnly=true;
            enums.Set(name,DynValue.NewTable(value));
        }
    }

    private void InstallLocalHumanoidLimbQueries(SceneNode humanoid,Table instance)
    {
        foreach(var method in new[]{"GetLimb","GetBodyPartR15"})
            instance.Set(method,DynValue.NewCallback((_,args)=>
            {
                var index=GetInstanceMethodArgumentIndex(humanoid,args);
                if(!IsLiveInstance(humanoid,instance)||args.Count!=index+1||ReadLiveInstance(args[index]) is not {} part)
                    throw new ScriptRuntimeException($"Humanoid:{method} requires a live Instance.");
                SynchronizeInstances();
                if(!IsLiveInstance(humanoid,instance)||!IsLiveInstance(part,args[index].Table))
                    throw new ScriptRuntimeException($"Humanoid:{method} requires live Instances.");
                var parent=FindParentNode(humanoid);
                if(parent is null||!SceneNodeTypes.IsModel(parent)||!ReferenceEquals(FindParentNode(part),parent))
                {
                    if(method=="GetLimb")throw new ScriptRuntimeException("GetLimb requires a sibling of the Humanoid.");
                    return DynValue.NewString("Unknown");
                }
                var name=LivePartName(part);
                if(!IsBasePart(part)||name is null)return DynValue.NewString("Unknown");
                if(method=="GetBodyPartR15")
                    return DynValue.NewString(LocalR15LimbNames.ContainsKey(name)?(name=="HumanoidRootPart"?"RootPart":name):"Unknown");
                return DynValue.NewString(LocalR15LimbNames.GetValueOrDefault(name)??LocalR6LimbNames.GetValueOrDefault(name)??"Unknown");
            }));
    }
}

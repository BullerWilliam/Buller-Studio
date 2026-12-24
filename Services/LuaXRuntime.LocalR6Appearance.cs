using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private static readonly (string Name,string Property)[] LocalR6ColorParts=
    [("Head","HeadColor"),("Torso","TorsoColor"),("Left Arm","LeftArmColor"),("Right Arm","RightArmColor"),("Left Leg","LeftLegColor"),("Right Leg","RightLegColor")];
    private readonly Dictionary<string,List<ScriptCallback>> localR6DescriptionCallbacks=new(StringComparer.Ordinal);
    private readonly HashSet<string> applyingLocalR6Description=new(StringComparer.Ordinal);

    private static HumanoidDescriptionData CopyLocalR6Description(HumanoidDescriptionData source)
    {
        var copy=new HumanoidDescriptionData();
        foreach(var property in HumanoidDescriptionData.Colors)
        {
            var rgb=source.GetColor(property);
            if(rgb.Length!=3||rgb.Any(component=>!float.IsFinite(component)||component<0||component>1))
                throw new ScriptRuntimeException("Invalid local R6 body color.");
            copy.ColorValues[property]=(float[])rgb.Clone();
        }
        return copy;
    }

    private static HumanoidDescriptionData CaptureLocalR6Description(SceneNode description)
    {
        var data=description.HumanoidDescription??new HumanoidDescriptionData();
        if(HumanoidDescriptionData.Assets.Any(name=>data.GetNumber(name)!=0)||
           HumanoidDescriptionData.Accessories.Any(name=>data.GetAccessory(name).Length!=0)||
           HumanoidDescriptionData.Scales.Any(name=>data.GetNumber(name)!=(name is "BodyTypeScale" or "ProportionScale"?0:1))||
           HumanoidDescriptionData.Booleans.Any(data.GetBoolean)||data.Emotes.Count!=0||data.EquippedEmotes.Count!=0||description.Children.Count!=0)
            throw new ScriptRuntimeException("Local R6 descriptions support body colors and default scales only; appearance assets, avatar settings, emotes and description children are unsupported.");
        return CopyLocalR6Description(data);
    }

    private void InstallLocalR6Appearance(SceneNode humanoid,Table instance)
    {
        instance.Set("GetAppliedDescription",DynValue.NewCallback((_,args)=>
        {
            var i=GetInstanceMethodArgumentIndex(humanoid,args);
            if(args.Count!=i||!IsLiveInstance(humanoid,instance)||humanoid.LocalAppliedR6Description is not {} snapshot)
                throw new ScriptRuntimeException("No cached local generated R6 description.");
            var result=new SceneNode{Type="HumanoidDescription",Name="HumanoidDescription",HumanoidDescription=CopyLocalR6Description(snapshot)};
            createdNodes[result.Id]=result;
            var value=CreateInstance(result);
            instances[result.Id]=value;
            return DynValue.NewTable(value);
        }));
        foreach(var name in new[]{"ApplyDescriptionAsync","ApplyDescriptionResetAsync"})
            instance.Set(name,DynValue.NewCallback((_,args)=>ApplyLocalR6Description(humanoid,instance,args)));
        var signal=new Table(script);
        runtimeTypeTags.Add(signal,new LuaXTypeTag("RBXScriptSignal"));
        signal.Set("Connect",DynValue.NewCallback((_,args)=>
        {
            var i=GetServiceMethodArgumentIndex(signal,args);
            return IsLiveInstance(humanoid,instance)&&args.Count==i+1
                ?ConnectScriptCallback(localR6DescriptionCallbacks,humanoid.Id,args[i],"Humanoid.ApplyDescriptionFinished"):DynValue.Nil;
        }));
        signal.ReadOnly=true;
        instance.Set("ApplyDescriptionFinished",DynValue.NewTable(signal));
    }

    private DynValue ApplyLocalR6Description(SceneNode humanoid,Table instance,CallbackArguments args)
    {
        var i=GetInstanceMethodArgumentIndex(humanoid,args);
        if(!IsLiveInstance(humanoid,instance)||humanoid.LocalAppliedR6Description is null||args.Count<i+1||args.Count>i+2||
           ReadLiveInstance(args[i]) is not {Type:"HumanoidDescription"} description||
           args.Count==i+2&&(args[i+1].Type!=DataType.String||args[i+1].String is not ("Default" or "ClientOnly" or "Always")))
            throw new ScriptRuntimeException("Expected a cached local generated R6 humanoid and live HumanoidDescription.");
        if(!applyingLocalR6Description.Add(humanoid.Id))throw new ScriptRuntimeException("Local R6 description application is already in progress.");
        try
        {
            SynchronizeInstances();
            if(!IsLiveInstance(humanoid,instance)||!IsLiveInstance(description,args[i].Table)||FindParentNode(humanoid) is not {Type:"Model"} model)
                throw new ScriptRuntimeException("The local R6 humanoid or description is no longer live.");
            var snapshot=CaptureLocalR6Description(description);
            var bodies=model.Children.Where(n=>n.Type=="BodyColors").ToArray();
            var parts=model.Children.Where(SceneNodeTypes.IsBasePart).ToArray();
            if(bodies.Length!=1||parts.Length!=7||model.Children.Count(n=>n.Type=="Humanoid")!=1||
               parts.Count(n=>n.Type=="Part"&&n.Name=="HumanoidRootPart")!=1||
               model.Children.Any(n=>n.Type is "Accessory" or "Hat" or "Shirt" or "Pants" or "ShirtGraphic" or "CharacterMesh"))
                throw new ScriptRuntimeException("Local R6 appearance application requires its original complete plain rig.");
            var colorNode=bodies[0];
            if(!instances.TryGetValue(colorNode.Id,out var colorValue))throw new ScriptRuntimeException("Local R6 BodyColors is not live.");
            var updates=new List<(SceneNode Part,Table Instance,string Property,string Hex)>();
            foreach(var (name,property) in LocalR6ColorParts)
            {
                var candidates=parts.Where(n=>n.Name==name&&n.Type=="Part").ToArray();
                if(candidates.Length!=1||!instances.TryGetValue(candidates[0].Id,out var partValue))
                    throw new ScriptRuntimeException("Local R6 body parts are missing or ambiguous.");
                var rgb=snapshot.GetColor(property);
                updates.Add((candidates[0],partValue,property+"3",ReadColor(CreateColor(rgb[0],rgb[1],rgb[2]),"#FFFFFF")));
            }
            // Commit the entire supported appearance before dispatching any user callbacks.
            var changed=new List<(SceneNode Node,string Property,DynValue Value)>();
            foreach(var (part,partValue,property,hex) in updates)
            {
                var value=ColorValue(hex);
                if(part.Color!=hex)changed.Add((part,"Color",value));
                if(BodyColorsService.GetColor(colorNode,property)!=hex)changed.Add((colorNode,property,value));
                part.Color=hex;
                partValue.Set("Color",value);
                BodyColorsService.SetColor(colorNode,property,hex);
                colorValue.Set(property,value);
            }
            humanoid.LocalAppliedR6Description=snapshot;
            foreach(var (node,property,value) in changed)
                if(instances.ContainsKey(node.Id))NotifyPropertyChanged(node,property,value);
            if(IsLiveInstance(humanoid,instance)&&localR6DescriptionCallbacks.TryGetValue(humanoid.Id,out var callbacks))
                foreach(var callback in callbacks.ToArray())StartConnectedInteractionCallback(callback,args[i]);
            return DynValue.Nil;
        }
        finally { applyingLocalR6Description.Remove(humanoid.Id); }
    }
}

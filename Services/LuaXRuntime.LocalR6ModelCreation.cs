using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private readonly HashSet<string> generatedLocalR6Models=new(StringComparer.Ordinal);

    private void InstallLocalRigCreationEnums(Table enums)
    {
        foreach(var (name,values) in new (string,string[])[]
        {
            ("HumanoidRigType",["R6","R15"]),
            ("AssetTypeVerification",["Default","ClientOnly","Always"])
        })
        {
            var value=new Table(script);
            foreach(var item in values)value.Set(item,DynValue.NewString(item));
            value.ReadOnly=true;
            enums.Set(name,DynValue.NewTable(value));
        }
    }

    private void InstallLocalR6ModelCreation(SceneNode players,Table instance)
    {
        instance.Set("CreateHumanoidModelFromDescriptionAsync",DynValue.NewCallback((_,args)=>
        {
            var i=GetInstanceMethodArgumentIndex(players,args);
            if(!IsLiveInstance(players,instance)||args.Count<i+2||args.Count>i+3||
               ReadLiveInstance(args[i]) is not {Type:"HumanoidDescription"} description||
               args[i+1].Type!=DataType.String||args[i+1].String!="R6")
                throw new ScriptRuntimeException("Local model creation requires a live HumanoidDescription and R6 rig type.");
            if(args.Count==i+3&&(args[i+2].Type!=DataType.String||args[i+2].String is not ("Default" or "ClientOnly" or "Always")))
                throw new ScriptRuntimeException("Invalid asset verification mode.");
            SynchronizeInstances();
            if(!IsLiveInstance(description,args[i].Table))
                throw new ScriptRuntimeException("The HumanoidDescription is no longer live.");
            var data=description.HumanoidDescription??new HumanoidDescriptionData();
            if(HumanoidDescriptionData.Assets.Any(name=>data.GetNumber(name)!=0)||
               HumanoidDescriptionData.Accessories.Any(name=>data.GetAccessory(name).Length!=0)||
               HumanoidDescriptionData.Scales.Any(name=>data.GetNumber(name)!=(name is "BodyTypeScale" or "ProportionScale"?0:1))||
               HumanoidDescriptionData.Booleans.Any(data.GetBoolean)||description.Children.Count!=0)
                throw new ScriptRuntimeException("Local R6 model creation supports body colors and default scales only; appearance assets, avatar settings and description children are unsupported.");
            generatedLocalR6Models.RemoveWhere(id=>!instances.ContainsKey(id));
            if(generatedLocalR6Models.Count>=128)throw new ScriptRuntimeException("Local generated rig limit reached.");
            var model=MakeLocalR6Model(data);
            var nodes=new[]{model}.Concat(GameProjectStore.Flatten(model.Children)).ToArray();
            foreach(var node in nodes)createdNodes[node.Id]=node;
            foreach(var node in nodes)
            {
                instances[node.Id]=CreateInstance(node);
                if(node.Type=="Humanoid")humanoidWasAlive[node.Id]=node.Health>0;
            }
            foreach(var node in nodes)
            {
                var parent=FindParentNode(node);
                var value=instances[node.Id];
                value.Set("Parent",parent is not null?DynValue.NewTable(instances[parent.Id]):DynValue.Nil);
                RefreshParentChildren(node);
                if(node.Type=="Motor6D")
                {
                    value.Set("Part0",GetPartReferenceValue(node.Part0));
                    value.Set("Part1",GetPartReferenceValue(node.Part1));
                }
                else if(node.Type=="Model")value.Set("PrimaryPart",GetModelPrimaryPartReference(node));
            }
            generatedLocalR6Models.Add(model.Id);
            return DynValue.NewTable(instances[model.Id]);
        }));
    }

    private SceneNode MakeLocalR6Model(HumanoidDescriptionData description)
    {
        var model=new SceneNode{Type="Model",Name="Model",Position=[0,0,0],HasModelPivot=true};
        var colors=new SceneNode{Type="BodyColors",Name="Body Colors"};
        string Color(string property)
        {
            var rgb=description.GetColor(property);
            return ReadColor(CreateColor(rgb[0],rgb[1],rgb[2]),"#FFFFFF");
        }
        SceneNode BodyPart(string name,string property,float[] size,float[] position,bool collidable)
        {
            var color=Color(property);
            BodyColorsService.SetColor(colors,property+"3",color);
            var part=new SceneNode{Type="Part",Name=name,Shape="Block",Color=color,Size=size,Position=position,Anchored=false,
                CanCollide=collidable,CanTouch=true,Massless=true};
            model.Children.Add(part);
            return part;
        }
        var root=new SceneNode{Type="Part",Name="HumanoidRootPart",Shape="Block",Position=[0,0,0],Size=[2,2,1],Anchored=false,
            Transparency=1,CastShadow=false,CanCollide=false,CanTouch=false,CanQuery=false,Massless=false};
        model.Children.Add(root);
        model.PrimaryPart=root.Id;
        var humanoid=new SceneNode{Type="Humanoid",Name="Humanoid"};
        humanoid.Children.Add(new SceneNode{Type="Animator",Name="Animator"});
        model.Children.Add(humanoid);
        model.Children.Add(colors);
        var torso=BodyPart("Torso","TorsoColor",[2,2,1],[0,0,0],true);
        var head=BodyPart("Head","HeadColor",[2,1,1],[0,1.5f,0],true);
        var leftArm=BodyPart("Left Arm","LeftArmColor",[1,2,1],[-1.5f,0,0],false);
        var rightArm=BodyPart("Right Arm","RightArmColor",[1,2,1],[1.5f,0,0],false);
        var leftLeg=BodyPart("Left Leg","LeftLegColor",[1,2,1],[-.5f,-2,0],true);
        var rightLeg=BodyPart("Right Leg","RightLegColor",[1,2,1],[.5f,-2,0],true);
        void Joint(string name,SceneNode a,SceneNode b,float[] c0,float[] c1)
        {
            a.Children.Add(new SceneNode{Type="Motor6D",Name=name,Part0=a.Id,Part1=b.Id,
                Part0OffsetPosition=c0,Part1OffsetPosition=c1,Enabled=true});
        }
        Joint("RootJoint",root,torso,[0,0,0],[0,0,0]);
        Joint("Neck",torso,head,[0,1,0],[0,-.5f,0]);
        Joint("Left Shoulder",torso,leftArm,[-1,.5f,0],[.5f,.5f,0]);
        Joint("Right Shoulder",torso,rightArm,[1,.5f,0],[-.5f,.5f,0]);
        Joint("Left Hip",torso,leftLeg,[-.5f,-1,0],[0,1,0]);
        Joint("Right Hip",torso,rightLeg,[.5f,-1,0],[0,1,0]);
        return model;
    }
}

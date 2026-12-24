using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private readonly HashSet<string> changingHumanoidTools=new(StringComparer.Ordinal);
    private readonly Dictionary<string,string> explicitHumanoidToolParents=new(StringComparer.Ordinal);

    private void InstallHumanoidToolApi(SceneNode humanoid,Table instance)
    {
        instance.Set("EquipTool",DynValue.NewCallback((_,args)=>
        {
            int i=GetInstanceMethodArgumentIndex(humanoid,args);
            if(args.Count!=i+1||ReadLiveInstance(args[i]) is not {Type:"Tool"} tool)
                throw new ScriptRuntimeException("EquipTool expects a live Tool.");
            if(FindParentNode(humanoid) is {} owner&&changingHumanoidTools.Contains(owner.Id))return DynValue.Nil;
            SynchronizeInstances();
            EquipHumanoidTool(humanoid,tool);
            return DynValue.Nil;
        }));
        instance.Set("UnequipTools",DynValue.NewCallback((_,args)=>
        {
            if(args.Count!=GetInstanceMethodArgumentIndex(humanoid,args))throw new ScriptRuntimeException("UnequipTools takes no arguments.");
            if(FindParentNode(humanoid) is {} owner&&changingHumanoidTools.Contains(owner.Id))return DynValue.Nil;
            SynchronizeInstances();
            UnequipHumanoidTools(humanoid);
            return DynValue.Nil;
        }));
    }

    private bool IsLiveAttachedToolCharacter(SceneNode humanoid,out SceneNode character)
    {
        character=null!;
        if(humanoid.Type!="Humanoid"||!instances.ContainsKey(humanoid.Id)||FindParentNode(humanoid) is not {} model||
            !SceneNodeTypes.IsModel(model)||!IsAttached(model)||!instances.ContainsKey(model.Id))return false;
        character=model;return true;
    }

    private SceneNode? HumanoidPlayerBackpack(SceneNode character)
    {
        var player=project.Players.Children.FirstOrDefault(p=>p.Type=="Player"&&p.Character==character.Id&&instances.ContainsKey(p.Id));
        return player?.Children.FirstOrDefault(n=>n.Type=="Backpack"&&instances.ContainsKey(n.Id));
    }

    private static bool CanUseEquippedTool(SceneNode tool)=>!tool.RequiresHandle||
        tool.Children.Any(n=>n.Name=="Handle"&&SceneNodeTypes.IsBasePart(n));

    public SceneNode? GetEquippedHumanoidTool(SceneNode character)=>IsAttached(character)
        ?character.Children.FirstOrDefault(n=>n.Type=="Tool"&&equippedToolIds.Contains(n.Id)&&instances.ContainsKey(n.Id)&&CanUseEquippedTool(n)&&
            (!explicitHumanoidToolParents.TryGetValue(n.Id,out var owner)||owner==character.Id))
        :null;

    private bool MoveHumanoidTool(SceneNode tool,SceneNode parent)
    {
        if(!SetParent(tool,parent)||!instances.ContainsKey(tool.Id)||!ReferenceEquals(FindParentNode(tool),parent))return false;
        if(!instances.TryGetValue(parent.Id,out var parentTable))return false;
        NotifyPropertyChanged(tool,"Parent",DynValue.NewTable(parentTable));
        return instances.ContainsKey(tool.Id)&&ReferenceEquals(FindParentNode(tool),parent);
    }

    public bool EquipHumanoidTool(SceneNode humanoid,SceneNode tool)
    {
        if(!IsLiveAttachedToolCharacter(humanoid,out var character)||tool.Type!="Tool"||!instances.ContainsKey(tool.Id)||
            !GameProjectStore.CanParentNode(project,tool,character)||!changingHumanoidTools.Add(character.Id))return false;
        try
        {
            var existing=character.Children.Where(n=>n.Type=="Tool"&&!ReferenceEquals(n,tool)).ToArray();
            var backpack=HumanoidPlayerBackpack(character);
            if(existing.Length>0&&(backpack is null||existing.Any(n=>!GameProjectStore.CanParentNode(project,n,backpack))))return false;
            var oldParent=FindParentNode(tool);
            if(explicitHumanoidToolParents.TryGetValue(tool.Id,out var prior)&&oldParent?.Id!=prior)
                InvokeToolEquipped(tool.Id,false);
            if(!instances.ContainsKey(tool.Id))return false;
            oldParent=FindParentNode(tool);
            if(oldParent is not null&&!ReferenceEquals(oldParent,character)&&equippedToolIds.Contains(tool.Id))return false;
            foreach(var old in existing)
            {
                if(!instances.ContainsKey(old.Id)||!ReferenceEquals(FindParentNode(old),character))continue;
                if(backpack is null||!MoveHumanoidTool(old,backpack))continue;
                if(equippedToolIds.Contains(old.Id))InvokeToolEquipped(old.Id,false);
                if(!IsLiveAttachedToolCharacter(humanoid,out var current)||!ReferenceEquals(current,character))return false;
            }
            if(character.Children.Any(n=>n.Type=="Tool"&&!ReferenceEquals(n,tool))||
                !instances.ContainsKey(tool.Id)||!ReferenceEquals(FindParentNode(tool),character)&&!MoveHumanoidTool(tool,character))return false;
            if(CanUseEquippedTool(tool)&&!equippedToolIds.Contains(tool.Id))
            {
                explicitHumanoidToolParents[tool.Id]=character.Id;
                InvokeToolEquipped(tool.Id,true);
            }
            else if(!CanUseEquippedTool(tool)&&equippedToolIds.Contains(tool.Id))InvokeToolEquipped(tool.Id,false);
            return instances.ContainsKey(tool.Id)&&ReferenceEquals(FindParentNode(tool),character);
        }
        finally{changingHumanoidTools.Remove(character.Id);}
    }

    public bool UnequipHumanoidTools(SceneNode humanoid)
    {
        if(!IsLiveAttachedToolCharacter(humanoid,out var character)||!changingHumanoidTools.Add(character.Id))return false;
        try
        {
            var backpack=HumanoidPlayerBackpack(character);
            var equipped=character.Children.Where(n=>n.Type=="Tool").ToArray();
            if(equipped.Length==0)return true;
            if(backpack is null||equipped.Any(n=>!GameProjectStore.CanParentNode(project,n,backpack)))return false;
            foreach(var tool in equipped)
            {
                if(!instances.ContainsKey(tool.Id)||!ReferenceEquals(FindParentNode(tool),character))continue;
                if(!MoveHumanoidTool(tool,backpack))continue;
                if(equippedToolIds.Contains(tool.Id))InvokeToolEquipped(tool.Id,false);
            }
            return !character.Children.Any(n=>n.Type=="Tool");
        }
        finally{changingHumanoidTools.Remove(character.Id);}
    }
}

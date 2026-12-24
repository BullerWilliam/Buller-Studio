using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private readonly HashSet<string> resettingLocalBackpacks=new(StringComparer.Ordinal);
    private static bool IsLocalStarterGearProperty(SceneNode node,string name)=>node.Type=="StarterGear"&&name.Equals("Loaded",StringComparison.OrdinalIgnoreCase);
    private DynValue GetLocalStarterGearLoaded(SceneNode node)=>DynValue.NewBoolean(FindParentNode(node) is {Type:"Player"} player&&IsAttached(player)&&instances.ContainsKey(player.Id));
    public SceneNode? ResetLocalPlayerBackpack(SceneNode player)
    {
        if(player.Type!="Player"||!instances.ContainsKey(player.Id)||!IsAttached(player)||!resettingLocalBackpacks.Add(player.Id))return null;
        try
        {
            var gear=LocalInventoryService.EnsureStarterGear(player);
            if(!instances.ContainsKey(gear.Id))RegisterExternalSubtree(gear);
            var prepared=LocalInventoryService.PrepareBackpack(project,player);
            foreach(var previous in player.Children.Where(n=>n.Type=="Backpack").ToArray())
                if(instances.ContainsKey(previous.Id))DestroyInstance(previous);
                else player.Children.Remove(previous);
            if(!instances.ContainsKey(player.Id)||!IsAttached(player))return null;
            var replacement=player.Children.FirstOrDefault(n=>n.Type=="Backpack");
            if(replacement is null)
            {
                replacement=prepared.Backpack;
                player.Children.Add(replacement);
            }
            else replacement.Children.AddRange(prepared.Backpack.Children);
            project.Scripts.AddRange(prepared.Scripts);
            RegisterExternalSubtree(replacement);
            QueueRunnableScripts(replacement);
            return replacement;
        }
        finally{resettingLocalBackpacks.Remove(player.Id);}
    }
}

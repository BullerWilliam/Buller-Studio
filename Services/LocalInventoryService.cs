using BullerStudio.Models;

namespace BullerStudio.Services;

public static class LocalInventoryService
{
    public sealed record PreparedBackpack(SceneNode Backpack,IReadOnlyList<GameScript> Scripts);
    public static SceneNode EnsureStarterGear(SceneNode player)
    {
        if(player.Type!="Player")throw new ArgumentException("Expected a local Player.");
        var gear=player.Children.FirstOrDefault(n=>n.Type=="StarterGear");
        if(gear is not null)return gear;
        gear=new SceneNode{Type="StarterGear",Name="StarterGear"};
        player.Children.Add(gear);return gear;
    }
    public static PreparedBackpack PrepareBackpack(GameProject project,SceneNode player)
    {
        var gear=EnsureStarterGear(player);
        var template=new SceneNode{Type="Backpack",Name="Backpack",Children=[..project.StarterPack.Children,..gear.Children]};
        var backpack=GameProjectStore.CloneSubtree(template,out var ids,respectArchivable:true)
            ??throw new InvalidOperationException("Could not copy local inventory templates.");
        var scripts=new List<GameScript>();
        var originals=project.Scripts.GroupBy(s=>s.Id).ToDictionary(group=>group.Key,group=>group.First(),StringComparer.Ordinal);
        var clonedNodes=GameProjectStore.Flatten(backpack.Children).ToDictionary(n=>n.Id,StringComparer.Ordinal);
        foreach(var (sourceId,cloneId) in ids)
            if(originals.TryGetValue(sourceId,out var source)&&clonedNodes.TryGetValue(cloneId,out var clonedNode)&&
                (SceneNodeTypes.IsBaseScript(clonedNode)||clonedNode.Type=="ModuleScript"))
                scripts.Add(new GameScript{Id=cloneId,Name=clonedNode.Name,Source=source.Source});
        return new(backpack,scripts);
    }
    public static SceneNode? EnsurePlayerContainers(GameProject project,SceneNode player)
    {
        EnsureStarterGear(player);
        if(player.Children.Any(n=>n.Type=="Backpack"))return null;
        var hasCharacter=player.Character.Length>0&&GameProjectStore.Flatten(project.Workspace.Children).Any(n=>n.Id==player.Character&&SceneNodeTypes.IsModel(n));
        var prepared=hasCharacter?PrepareBackpack(project,player):new PreparedBackpack(new SceneNode{Type="Backpack",Name="Backpack"},[]);
        player.Children.Add(prepared.Backpack);project.Scripts.AddRange(prepared.Scripts);
        return prepared.Backpack;
    }
}

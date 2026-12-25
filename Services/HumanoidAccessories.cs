using BullerStudio.Models;

namespace BullerStudio.Services;

internal static class HumanoidAccessories
{
    internal static SceneNode[] Snapshot(SceneNode humanoid, SceneNode? character)
    {
        if (humanoid.Type != "Humanoid" || character?.Type != "Model" ||
            !character.Children.Contains(humanoid)) return [];
        return character.Children.Where(child => child.Type is "Accessory" or "Hat").ToArray();
    }
}

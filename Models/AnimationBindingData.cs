using System.Text.Json.Serialization;
namespace BullerStudio.Models;
public sealed class AnimationBindingData
{
    public string SlotName { get; set; } = "";
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? TargetId { get; set; }
}

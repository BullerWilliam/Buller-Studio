namespace BullerStudio.Models;

public sealed class NavigationLinkData
{
    public bool Bidirectional { get; set; } = true;
    public string Label { get; set; } = string.Empty;
    public string TraversalType { get; set; } = "None";
    public string StartAttachment { get; set; } = string.Empty;
    public string EndAttachment { get; set; } = string.Empty;
    public void Normalize()
    {
        Label ??= string.Empty; TraversalType ??= "None"; StartAttachment ??= string.Empty; EndAttachment ??= string.Empty;
        if (Label.Length > 64) Label = Label[..64];
        if (TraversalType.Length > 64) TraversalType = TraversalType[..64];
    }
}

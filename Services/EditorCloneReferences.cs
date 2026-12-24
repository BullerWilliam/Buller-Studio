using BullerStudio.Models;

namespace BullerStudio.Services;

public static class EditorCloneReferences
{
    public static void MergeClipboardIds(Dictionary<string, string> batchIds,
        IReadOnlyDictionary<string, string> originalToSnapshotIds, IReadOnlyDictionary<string, string> snapshotToCloneIds)
    {
        foreach (var (snapshotId, cloneId) in snapshotToCloneIds) batchIds[snapshotId] = cloneId;
        foreach (var (originalId, snapshotId) in originalToSnapshotIds)
            if (snapshotToCloneIds.TryGetValue(snapshotId, out var cloneId)) batchIds[originalId] = cloneId;
    }

    public static void Remap(IEnumerable<SceneNode> roots, IReadOnlyDictionary<string, string> ids)
    {
        string Resolve(string value) => ids.TryGetValue(value, out var id) ? id : value;
        void Visit(SceneNode node)
        {
            node.Part0 = Resolve(node.Part0);
            node.Part1 = Resolve(node.Part1);
            node.PrimaryPart = Resolve(node.PrimaryPart);
            node.Attachment0 = Resolve(node.Attachment0);
            node.Attachment1 = Resolve(node.Attachment1);
            node.Subject = Resolve(node.Subject);
            node.Character = Resolve(node.Character);
            node.Occupant = Resolve(node.Occupant);
            node.ObjectValueId = Resolve(node.ObjectValueId);
            node.SoundGroupId = Resolve(node.SoundGroupId);
            node.Adornee = Resolve(node.Adornee);
            node.ViewportCurrentCameraId = Resolve(node.ViewportCurrentCameraId);
            if(node.GuiDirectionLinks is {} directions)
                foreach(var key in directions.Keys.ToArray())directions[key]=Resolve(directions[key]);
            node.Team = Resolve(node.Team);
            node.CompressorSideChainId = Resolve(node.CompressorSideChainId);
            foreach (var child in node.Children) Visit(child);
        }
        foreach (var root in roots) Visit(root);
    }
}

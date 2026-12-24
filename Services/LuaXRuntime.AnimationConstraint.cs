using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private static string? AnimationConstraintProperty(SceneNode node, string name) =>
        node.Type == "AnimationConstraint" ? AnimationConstraintData.Properties.FirstOrDefault(property => property.Equals(name, StringComparison.OrdinalIgnoreCase)) : null;

    private SceneNode? AnimationConstraintAttachment(SceneNode node, bool second) =>
        FindNode(second ? node.Attachment1 : node.Attachment0) is { } attachment && SceneNodeTypes.IsAttachment(attachment) && instances.ContainsKey(attachment.Id) ? attachment : null;

    private SceneNode? AnimationConstraintPart(SceneNode node, bool second)
    {
        var attachment = AnimationConstraintAttachment(node, second);
        return attachment is not null && FindParentNode(attachment) is { } part && IsBasePart(part) && instances.ContainsKey(part.Id) ? part : null;
    }

    private bool AnimationConstraintActive(SceneNode node)
    {
        bool InWorkspace(SceneNode item)
        {
            for (SceneNode? current = item; current is not null; current = FindParentNode(current))
                if (ReferenceEquals(current, project.Workspace)) return true;
            return false;
        }
        return node.Enabled && InWorkspace(node) && AnimationConstraintPart(node, false) is { } part0 && AnimationConstraintPart(node, true) is { } part1
            && part0.Id != part1.Id && InWorkspace(part0) && InWorkspace(part1);
    }

    private DynValue GetAnimationConstraintProperty(SceneNode node, string name)
    {
        var data = node.AnimationConstraint ?? new AnimationConstraintData();
        return name switch
        {
            "Attachment0" or "Attachment1" => AnimationConstraintAttachment(node, name == "Attachment1") is { } attachment ? GetAttachmentReferenceValue(attachment.Id) : DynValue.Nil,
            "Part0" or "Part1" => AnimationConstraintPart(node, name == "Part1") is { } part ? GetPartReferenceValue(part.Id) : DynValue.Nil,
            "C0" or "C1" => AnimationConstraintAttachment(node, name == "C1") is { } frameAttachment ? GetAttachmentFrameValue(frameAttachment, false) : DynValue.Nil,
            "Transform" => MakeCFrame([.. data.Transform]),
            "IsKinematic" => DynValue.NewBoolean(data.IsKinematic),
            "Color" => MakeBrickColor(BrickColorPalette.FromNumber(data.BrickColorNumber)),
            "Enabled" => DynValue.NewBoolean(node.Enabled),
            "Visible" => DynValue.NewBoolean(data.Visible),
            "Active" => DynValue.NewBoolean(AnimationConstraintActive(node)),
            _ when AnimationConstraintData.NumericProperties.Contains(name) => DynValue.NewNumber(data.GetNumber(name)),
            _ => DynValue.Nil
        };
    }

    private void NotifyAnimationConstraintAttachment(SceneNode node, string name, bool beforeActive)
    {
        var suffix = name == "Attachment0" ? "0" : "1";
        foreach (var property in new[] { name, "Part" + suffix, "C" + suffix })
            if (instances.ContainsKey(node.Id)) NotifyPropertyChanged(node, property, GetAnimationConstraintProperty(node, property));
        if (instances.ContainsKey(node.Id) && beforeActive != AnimationConstraintActive(node))
            NotifyPropertyChanged(node, "Active", DynValue.NewBoolean(AnimationConstraintActive(node)));
    }

    private DynValue SetAnimationConstraintProperty(SceneNode node, string name, DynValue value)
    {
        if (!instances.ContainsKey(node.Id)) return DynValue.Nil;
        var data = node.AnimationConstraint ?? new AnimationConstraintData();
        if (name is "Attachment0" or "Attachment1")
        {
            var reference = value.IsNil() ? null : ReadLiveInstance(value);
            if (!value.IsNil() && !SceneNodeTypes.IsAttachment(reference)) throw new ScriptRuntimeException("Expected a live Attachment or nil.");
            var id = reference?.Id ?? string.Empty;
            var old = name == "Attachment0" ? node.Attachment0 : node.Attachment1;
            if (old == id) return DynValue.Nil;
            var other = name == "Attachment0" ? node.Attachment1 : node.Attachment0;
            if (id.Length > 0 && id == other) throw new ScriptRuntimeException("Constraint attachments must be distinct.");
            var beforeActive = AnimationConstraintActive(node);
            if (name == "Attachment0") node.Attachment0 = id; else node.Attachment1 = id;
            NotifyAnimationConstraintAttachment(node, name, beforeActive);
            return DynValue.Nil;
        }
        if (name is "Enabled" or "Visible" or "IsKinematic")
        {
            if (value.Type != DataType.Boolean) throw new ScriptRuntimeException("Expected boolean.");
            var beforeActive = AnimationConstraintActive(node);
            var old = name == "Enabled" ? node.Enabled : name == "Visible" ? data.Visible : data.IsKinematic;
            if (old == value.Boolean) return DynValue.Nil;
            if (name == "Enabled") node.Enabled = value.Boolean;
            else if (name == "Visible") data.Visible = value.Boolean;
            else data.IsKinematic = value.Boolean;
            node.AnimationConstraint = data;
            NotifyPropertyChanged(node, name, value);
            if (name == "Enabled" && beforeActive != AnimationConstraintActive(node))
                NotifyPropertyChanged(node, "Active", DynValue.NewBoolean(AnimationConstraintActive(node)));
            return DynValue.Nil;
        }
        if (name == "Transform")
        {
            if (!IsTypedValue(value, "CFrame") || !cframeComponents.TryGetValue(value.Table, out var components) || components.Length != 12 || !components.All(float.IsFinite))
                throw new ScriptRuntimeException("Expected finite CFrame.");
            if (data.Transform.SequenceEqual(components)) return DynValue.Nil;
            data.Transform = [.. components];
        }
        else if (name == "Color")
        {
            if (!IsTypedValue(value, "BrickColor")) throw new ScriptRuntimeException("Expected BrickColor.");
            var number = (int)value.Table.Get("Number").Number;
            if (data.BrickColorNumber == number) return DynValue.Nil;
            data.BrickColorNumber = number;
        }
        else if (AnimationConstraintData.NumericProperties.Contains(name))
        {
            var old = data.GetNumber(name);
            if (value.Type != DataType.Number || !data.TrySetNumber(name, value.Number)) throw new ScriptRuntimeException("Expected nonnegative finite constraint parameter.");
            if (old == data.GetNumber(name)) return DynValue.Nil;
        }
        else throw new ScriptRuntimeException("AnimationConstraint alias is read-only.");
        node.AnimationConstraint = data;
        NotifyPropertyChanged(node, name, GetAnimationConstraintProperty(node, name));
        return DynValue.Nil;
    }
}

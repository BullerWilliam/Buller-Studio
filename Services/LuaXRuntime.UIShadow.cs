using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private static bool IsLocalUIShadowMember(SceneNode node, string name) =>
        node.Type == "UIShadow" && name.ToLowerInvariant() is "blurradius" or "offset" or "spread" or "inset" or "showbehindparent" or "mode";

    private DynValue GetLocalUIShadowMember(SceneNode node, string name) => name.ToLowerInvariant() switch
    {
        "blurradius" => CreateUDim(node.ShadowBlurRadius[0], node.ShadowBlurRadius[1]),
        "offset" => CreateUDim2Value(node.ShadowOffsetScale, node.ShadowOffset),
        "spread" => CreateUDim2Value(node.ShadowSpreadScale, node.ShadowSpread),
        "inset" => DynValue.NewBoolean(node.ShadowInset),
        "showbehindparent" => DynValue.NewBoolean(node.ShadowShowBehindParent),
        "mode" => DynValue.NewString(node.ShadowMode),
        _ => DynValue.Nil
    };

    private DynValue SetLocalUIShadowMember(SceneNode node, string name, DynValue value)
    {
        if (!instances.TryGetValue(node.Id,out var instance) || !IsLiveInstance(node,instance)) throw new ScriptRuntimeException("UIShadow is no longer live.");
        var normalized = name.ToLowerInvariant();
        switch (normalized)
        {
            case "blurradius":
                if (!TryReadUDim(value, out var blur)) throw new ScriptRuntimeException("UIShadow BlurRadius requires a UDim.");
                blur = UIShadowService.NormalizeUDim(blur, false);
                RemoveRawUIShadowMember(node, "BlurRadius");
                if (node.ShadowBlurRadius.SequenceEqual(blur)) return DynValue.Nil;
                node.ShadowBlurRadius = blur; NotifyPropertyChanged(node, "BlurRadius", GetLocalUIShadowMember(node, "BlurRadius")); return DynValue.Nil;
            case "offset":
                if (!IsTypedValue(value,"UDim2") || !TryReadUDim2(value, out var offsetScale, out var offset)) throw new ScriptRuntimeException("UIShadow Offset requires a UDim2.");
                offsetScale = UIShadowService.NormalizePair(offsetScale); offset = UIShadowService.NormalizePair(offset);
                RemoveRawUIShadowMember(node, "Offset");
                if (node.ShadowOffsetScale.SequenceEqual(offsetScale) && node.ShadowOffset.SequenceEqual(offset)) return DynValue.Nil;
                node.ShadowOffsetScale = offsetScale; node.ShadowOffset = offset; NotifyPropertyChanged(node, "Offset", GetLocalUIShadowMember(node, "Offset")); return DynValue.Nil;
            case "spread":
                if (!IsTypedValue(value,"UDim2") || !TryReadUDim2(value, out var spreadScale, out var spread)) throw new ScriptRuntimeException("UIShadow Spread requires a UDim2.");
                spreadScale = UIShadowService.NormalizePair(spreadScale); spread = UIShadowService.NormalizePair(spread);
                RemoveRawUIShadowMember(node, "Spread");
                if (node.ShadowSpreadScale.SequenceEqual(spreadScale) && node.ShadowSpread.SequenceEqual(spread)) return DynValue.Nil;
                node.ShadowSpreadScale = spreadScale; node.ShadowSpread = spread; NotifyPropertyChanged(node, "Spread", GetLocalUIShadowMember(node, "Spread")); return DynValue.Nil;
            case "inset":
                if (value.Type != DataType.Boolean) throw new ScriptRuntimeException("UIShadow Inset requires a boolean.");
                RemoveRawUIShadowMember(node, "Inset"); if (node.ShadowInset == value.Boolean) return DynValue.Nil;
                node.ShadowInset = value.Boolean; NotifyPropertyChanged(node, "Inset", value); return DynValue.Nil;
            case "showbehindparent":
                if (value.Type != DataType.Boolean) throw new ScriptRuntimeException("UIShadow ShowBehindParent requires a boolean.");
                RemoveRawUIShadowMember(node, "ShowBehindParent"); if (node.ShadowShowBehindParent == value.Boolean) return DynValue.Nil;
                node.ShadowShowBehindParent = value.Boolean; NotifyPropertyChanged(node, "ShowBehindParent", value); return DynValue.Nil;
            case "mode":
                if (value.Type != DataType.String || value.String is not ("Shape" or "Text")) throw new ScriptRuntimeException("Invalid UIShadow Mode.");
                RemoveRawUIShadowMember(node, "Mode"); if (node.ShadowMode == value.String) return DynValue.Nil;
                node.ShadowMode = value.String; NotifyPropertyChanged(node, "Mode", value); return DynValue.Nil;
            default: return DynValue.Nil;
        }
    }

    private void RemoveRawUIShadowMember(SceneNode node, string name)
    {
        if (instances.TryGetValue(node.Id, out var instance)) instance.Remove(name);
    }
}

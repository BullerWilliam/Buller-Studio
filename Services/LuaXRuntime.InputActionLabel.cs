using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private sealed record LocalPromptState(string BindingId, string Text, string Uri);
    private sealed record LocalPromptSnapshot(SceneNode Node, LocalPromptState State);

    private SceneNode? LocalPreferredBinding(SceneNode action)
    {
        if (action.Type != "InputAction" || !instances.ContainsKey(action.Id)) return null;
        var gamepad = lastInputType.StartsWith("Gamepad", StringComparison.Ordinal);
        if (lastInputType == "Touch" || lastInputType == "VR") return null;
        return action.Children.FirstOrDefault(child => child.Type == "InputBinding" && instances.ContainsKey(child.Id)
            && child.InputAction is { } config && config.GetTypeName(child) == "Automatic"
            && (gamepad ? SceneNodeTypes.GamepadKeyCodes : SceneNodeTypes.KeyboardKeyCodes).Contains(config.KeyCode)
            && config.KeyCode is not ("Unknown" or "None"));
    }

    private LocalPromptState ResolveLocalPrompt(SceneNode label)
    {
        if (FindNode(label.ObjectValueId) is not { Type: "InputAction" } action || LocalPreferredBinding(action) is not { } binding || binding.InputAction is not { } data)
            return new(string.Empty, string.Empty, string.Empty);
        var uri = data.DisplayImageUri;
        return new(binding.Id, uri.Length != 0 ? string.Empty : data.DisplayName.Length != 0 ? data.DisplayName : data.KeyCode, uri);
    }

    private Dictionary<string, LocalPromptSnapshot> CaptureLocalInputPrompts()
    {
        var result = new Dictionary<string, LocalPromptSnapshot>(StringComparer.Ordinal);
        foreach (var node in KnownNodes().Where(node => instances.ContainsKey(node.Id)))
        {
            if (node.Type == "InputAction")
                result[node.Id] = new(node, new(LocalPreferredBinding(node)?.Id ?? string.Empty, string.Empty, string.Empty));
            else if (node.Type == "InputActionLabel") result[node.Id] = new(node, ResolveLocalPrompt(node));
        }
        return result;
    }

    private void NotifyLocalInputPromptChanges(Dictionary<string, LocalPromptSnapshot> before)
    {
        foreach (var (id, previous) in before)
        {
            if (!instances.ContainsKey(id)) continue;
            var node = previous.Node;
            if (node.Type == "InputAction")
            {
                var current = LocalPreferredBinding(node)?.Id ?? string.Empty;
                if (current != previous.State.BindingId) NotifyPropertyChanged(node, "PreferredBinding", GetObjectValueReference(current));
                continue;
            }
            var resolved = ResolveLocalPrompt(node);
            if (resolved.Text != previous.State.Text) NotifyPropertyChanged(node, "ResolvedText", DynValue.NewString(resolved.Text));
            if (instances.ContainsKey(id) && resolved.Uri != previous.State.Uri) NotifyPropertyChanged(node, "ResolvedImageContent", MakeUriContent(resolved.Uri));
        }
    }

    private void InstallInputLabelEnums(Table enums)
    {
        foreach (var (name, values) in new[] { ("TextXAlignment", InputActionLabelData.XAlignments), ("TextYAlignment", InputActionLabelData.YAlignments) })
        {
            var items = new Table(script);
            foreach (var value in values) items.Set(value, DynValue.NewString(value));
            enums.Set(name, DynValue.NewTable(items));
        }
    }

    private static string? InputLabelProperty(SceneNode node, string name) =>
        node.Type == "InputActionLabel" ? InputActionLabelData.Properties.FirstOrDefault(property => property.Equals(name, StringComparison.OrdinalIgnoreCase)) : null;

    private DynValue GetInputLabelProperty(SceneNode node, string name)
    {
        var data = node.InputLabel ?? new InputActionLabelData();
        return name switch
        {
            "InputAction" => FindNode(node.ObjectValueId) is { Type: "InputAction" } ? GetObjectValueReference(node.ObjectValueId) : DynValue.Nil,
            "ResolvedText" => DynValue.NewString(ResolveLocalPrompt(node).Text),
            "ResolvedImageContent" => MakeUriContent(ResolveLocalPrompt(node).Uri),
            "FontFace" => MakeChatFont(data.FontFace),
            "ImageColor3" => CreateColor(data.ImageColor[0], data.ImageColor[1], data.ImageColor[2]),
            "TextColor3" => CreateColor(data.TextColor[0], data.TextColor[1], data.TextColor[2]),
            "ImageTransparency" => DynValue.NewNumber(data.ImageTransparency),
            "TextTransparency" => DynValue.NewNumber(data.TextTransparency),
            "TextSize" => DynValue.NewNumber(data.TextSize),
            "TextWrapped" => DynValue.NewBoolean(data.TextWrapped),
            "TextXAlignment" => DynValue.NewString(data.TextXAlignment),
            "TextYAlignment" => DynValue.NewString(data.TextYAlignment),
            _ => DynValue.Nil
        };
    }

    private DynValue SetInputLabelProperty(SceneNode node, string name, DynValue value)
    {
        if (!instances.ContainsKey(node.Id)) return DynValue.Nil;
        var data = node.InputLabel ?? new InputActionLabelData();
        switch (name)
        {
            case "InputAction":
                var reference = value.IsNil() ? null : ReadLiveInstance(value);
                if (!value.IsNil() && reference is not { Type: "InputAction" }) throw new ScriptRuntimeException("Expected a live InputAction or nil.");
                var id = reference?.Id ?? string.Empty;
                if (node.ObjectValueId == id) return DynValue.Nil;
                var before = CaptureLocalInputPrompts();
                node.ObjectValueId = id;
                NotifyPropertyChanged(node, name, GetInputLabelProperty(node, name));
                NotifyLocalInputPromptChanges(before);
                return DynValue.Nil;
            case "FontFace":
                if (value.Type != DataType.Table || !chatFonts.TryGetValue(value.Table, out var font)) throw new ScriptRuntimeException("Expected Font.");
                if (data.FontFace == font.Data) return DynValue.Nil;
                data.FontFace = font.Data; break;
            case "ImageColor3" or "TextColor3":
                if (!TryReadContrastColor(value, out var color)) throw new ScriptRuntimeException("Expected Color3.");
                if (color.SequenceEqual(name == "TextColor3" ? data.TextColor : data.ImageColor)) return DynValue.Nil;
                if (name == "TextColor3") data.TextColor = color; else data.ImageColor = color;
                break;
            case "ImageTransparency" or "TextTransparency" or "TextSize":
                if (value.Type != DataType.Number || !double.IsFinite(value.Number)) throw new ScriptRuntimeException("Expected a finite number.");
                var number = (float)Math.Clamp(value.Number, name == "TextSize" ? 1 : 0, name == "TextSize" ? 200 : 1);
                var old = name == "ImageTransparency" ? data.ImageTransparency : name == "TextTransparency" ? data.TextTransparency : data.TextSize;
                if (old == number) return DynValue.Nil;
                if (name == "ImageTransparency") data.ImageTransparency = number;
                else if (name == "TextTransparency") data.TextTransparency = number;
                else data.TextSize = number;
                break;
            case "TextWrapped":
                if (value.Type != DataType.Boolean) throw new ScriptRuntimeException("Expected boolean.");
                if (data.TextWrapped == value.Boolean) return DynValue.Nil;
                data.TextWrapped = value.Boolean; break;
            case "TextXAlignment" or "TextYAlignment":
                if (value.Type != DataType.String || !(name == "TextXAlignment" ? InputActionLabelData.XAlignments : InputActionLabelData.YAlignments).Contains(value.String))
                    throw new ScriptRuntimeException("Expected text alignment enum.");
                if ((name == "TextXAlignment" ? data.TextXAlignment : data.TextYAlignment) == value.String) return DynValue.Nil;
                if (name == "TextXAlignment") data.TextXAlignment = value.String; else data.TextYAlignment = value.String;
                break;
            default: throw new ScriptRuntimeException("Resolved input label properties are read-only.");
        }
        node.InputLabel = data;
        NotifyPropertyChanged(node, name, GetInputLabelProperty(node, name));
        return DynValue.Nil;
    }
}

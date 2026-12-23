using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private static readonly string[] DialogBehaviorTypes = ["SinglePlayer", "MultiplePlayers"];
    private static readonly string[] DialogPurposes = ["Quest", "Help", "Shop"];
    private static readonly string[] DialogTones = ["Neutral", "Friendly", "Enemy"];
    private static readonly string[] DialogProperties = ["InitialPrompt", "GoodbyeDialog", "GoodbyeChoiceActive", "BehaviorType", "Purpose", "Tone", "ConversationDistance", "TriggerDistance", "TriggerOffset"];
    private static readonly string[] DialogChoiceProperties = ["UserDialog", "ResponseDialog", "GoodbyeDialog", "GoodbyeChoiceActive"];

    private void InstallDialogEnums(Table enums)
    {
        foreach (var (name, values) in new[] { ("DialogBehaviorType", DialogBehaviorTypes), ("DialogPurpose", DialogPurposes), ("DialogTone", DialogTones) })
        {
            var table = new Table(script);
            foreach (var value in values) table.Set(value, DynValue.NewString(value));
            enums.Set(name, DynValue.NewTable(table));
        }
    }

    private static string? DialogProperty(SceneNode node, string name) =>
        (node.Type == "Dialog" ? DialogProperties : node.Type == "DialogChoice" ? DialogChoiceProperties : [])
        .FirstOrDefault(candidate => candidate.Equals(name, StringComparison.OrdinalIgnoreCase));

    private DynValue GetDialogProperty(SceneNode node, string name)
    {
        var data = node.DialogAuthoring ?? new DialogAuthoringData();
        return name switch
        {
            "InitialPrompt" => DynValue.NewString(data.InitialPrompt),
            "GoodbyeDialog" => DynValue.NewString(data.GoodbyeDialog),
            "GoodbyeChoiceActive" => DynValue.NewBoolean(data.GoodbyeChoiceActive),
            "UserDialog" => DynValue.NewString(data.UserDialog),
            "ResponseDialog" => DynValue.NewString(data.ResponseDialog),
            "BehaviorType" => DynValue.NewString(data.BehaviorType),
            "Purpose" => DynValue.NewString(data.Purpose),
            "Tone" => DynValue.NewString(data.Tone),
            "ConversationDistance" => DynValue.NewNumber(data.ConversationDistance),
            "TriggerDistance" => DynValue.NewNumber(data.TriggerDistance),
            "TriggerOffset" => VectorValue(data.TriggerOffset),
            _ => DynValue.Nil
        };
    }

    private DynValue SetDialogProperty(SceneNode node, string name, DynValue value)
    {
        if (!instances.ContainsKey(node.Id)) return DynValue.Nil;
        var before = GetDialogProperty(node, name);
        if (before.Type != value.Type) throw new ScriptRuntimeException("Dialog property has the wrong type.");
        var data = node.DialogAuthoring ?? new DialogAuthoringData();
        if (name == "TriggerOffset")
        {
            if (!TryReadVector3(value, out var offset)) throw new ScriptRuntimeException("TriggerOffset must be a Vector3.");
            var next = VectorArray(offset);
            if (next.SequenceEqual(data.TriggerOffset)) return DynValue.Nil;
            data.TriggerOffset = next;
        }
        else if (before.Type == DataType.Number)
        {
            if (!double.IsFinite(value.Number) || Math.Abs(value.Number) > float.MaxValue) throw new ScriptRuntimeException("Dialog distance must be finite.");
            var next = name == "TriggerDistance" ? Math.Clamp((float)value.Number, 0, 400) : Math.Max(0, (float)value.Number);
            if (next == before.Number) return DynValue.Nil;
            if (name == "TriggerDistance") data.TriggerDistance = next;
            else data.ConversationDistance = next;
        }
        else if (before.Type == DataType.Boolean)
        {
            if (before.Boolean == value.Boolean) return DynValue.Nil;
            data.GoodbyeChoiceActive = value.Boolean;
        }
        else
        {
            if (name == "BehaviorType" && !DialogBehaviorTypes.Contains(value.String) ||
                name == "Purpose" && !DialogPurposes.Contains(value.String) ||
                name == "Tone" && !DialogTones.Contains(value.String))
                throw new ScriptRuntimeException("Unknown dialog enum value.");
            if (before.String == value.String) return DynValue.Nil;
            switch (name)
            {
                case "InitialPrompt": data.InitialPrompt = value.String; break;
                case "GoodbyeDialog": data.GoodbyeDialog = value.String; break;
                case "UserDialog": data.UserDialog = value.String; break;
                case "ResponseDialog": data.ResponseDialog = value.String; break;
                case "BehaviorType": data.BehaviorType = value.String; break;
                case "Purpose": data.Purpose = value.String; break;
                case "Tone": data.Tone = value.String; break;
            }
        }
        node.DialogAuthoring = data;
        NotifyPropertyChanged(node, name, GetDialogProperty(node, name));
        return DynValue.Nil;
    }
}

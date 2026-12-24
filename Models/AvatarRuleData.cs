namespace BullerStudio.Models;

public sealed record AvatarRuleField(string Name, string Kind, string EnumName = "", string EnumDefault = "", float[]? Components = null);

public sealed class AvatarRuleData
{
    public static readonly IReadOnlyDictionary<string, string[]> EnumValues = new Dictionary<string, string[]>(StringComparer.Ordinal)
    {
        ["AvatarSettingsAccessoryMode"] = ["PlayerChoice", "CustomLimit"],
        ["AvatarSettingsAccessoryLimitMethod"] = ["Scale", "Remove", "PreviewScale", "PreviewRemove"],
        ["AvatarSettingsAnimationPacksMode"] = ["PlayerChoice", "StandardR15", "StandardR6"],
        ["GameAvatarType"] = ["R6", "R15", "PlayerChoice"],
        ["AvatarSettingsBuildMode"] = ["PlayerChoice", "CustomBuild"],
        ["AvatarSettingsScaleMode"] = ["PlayerChoice", "CustomScale"],
        ["AvatarSettingsClothingMode"] = ["PlayerChoice", "CustomLimit"],
        ["AvatarSettingsCollisionMode"] = ["Default", "SingleCollider", "Legacy"],
        ["AvatarSettingsTouchAndQueryDetectionMode"] = ["UseParts", "UseCollider", "UseHitbox"],
    };

    public static readonly IReadOnlyDictionary<string, AvatarRuleField[]> Fields = new Dictionary<string, AvatarRuleField[]>(StringComparer.Ordinal)
    {
        ["AvatarAccessoryRules"] =
        [
            new("AccessoryMode", "Enum", EnumName: "AvatarSettingsAccessoryMode", EnumDefault: "PlayerChoice"),
            new("BackAccessoryOverride", "AssetId"),
            new("EnableEmissives", "Boolean"),
            new("EnableSound", "Boolean"),
            new("EnableSpawnEffects", "Boolean"),
            new("EnableVFX", "Boolean"),
            new("FaceAccessoryOverride", "AssetId"),
            new("FrontAccessoryOverride", "AssetId"),
            new("HairAccessoryOverride", "AssetId"),
            new("HeadAccessoryOverride", "AssetId"),
            new("LimitBounds", "Vector3", Components: [0, 0, 0]),
            new("LimitMethod", "Enum", EnumName: "AvatarSettingsAccessoryLimitMethod", EnumDefault: "Remove"),
            new("NeckAccessoryOverride", "AssetId"),
            new("ShoulderAccessoryOverride", "AssetId"),
            new("WaistAccessoryOverride", "AssetId")
        ],
        ["AvatarAnimationRules"] =
        [
            new("AnimationPacksMode", "Enum", EnumName: "AvatarSettingsAnimationPacksMode", EnumDefault: "PlayerChoice"),
            new("CheerEmoteOverride", "AssetId"),
            new("ClimbAnimationOverride", "AssetId"),
            new("Dance2EmoteOverride", "AssetId"),
            new("Dance3EmoteOverride", "AssetId"),
            new("DanceEmoteOverride", "AssetId"),
            new("FallAnimationOverride", "AssetId"),
            new("IdleAltAnimationOverride", "AssetId"),
            new("IdleAnimationOverride", "AssetId"),
            new("JumpAnimationOverride", "AssetId"),
            new("LaughEmoteOverride", "AssetId"),
            new("MoodAnimationOverride", "AssetId"),
            new("PointEmoteOverride", "AssetId"),
            new("RunAnimationOverride", "AssetId"),
            new("SwimAnimationOverride", "AssetId"),
            new("SwimIdleAnimationOverride", "AssetId"),
            new("WalkAnimationOverride", "AssetId"),
            new("WaveEmoteOverride", "AssetId")
        ],
        ["AvatarBodyRules"] =
        [
            new("AvatarType", "Enum", EnumName: "GameAvatarType", EnumDefault: "R15"),
            new("BuildMode", "Enum", EnumName: "AvatarSettingsBuildMode", EnumDefault: "PlayerChoice"),
            new("CustomBuildBodyType", "NumberRange", Components: [0, 1]),
            new("CustomBuildHead", "NumberRange", Components: [.95f, 1]),
            new("CustomBuildHeight", "NumberRange", Components: [.9f, 1.05f]),
            new("CustomBuildProportions", "NumberRange", Components: [0, 1]),
            new("CustomBuildWidth", "NumberRange", Components: [.7f, 1]),
            new("CustomWorldHeight", "NumberRange", Components: [5.5f, 5.5f]),
            new("HeadOverride", "AssetId"),
            new("LeftArmOverride", "AssetId"),
            new("LeftLegOverride", "AssetId"),
            new("RightArmOverride", "AssetId"),
            new("RightLegOverride", "AssetId"),
            new("ScaleMode", "Enum", EnumName: "AvatarSettingsScaleMode", EnumDefault: "PlayerChoice"),
            new("TorsoOverride", "AssetId")
        ],
        ["AvatarClothingRules"] =
        [
            new("ClassicPantsOverride", "AssetId"),
            new("ClassicShirtOverride", "AssetId"),
            new("ClassicTShirtOverride", "AssetId"),
            new("ClothingMode", "Enum", EnumName: "AvatarSettingsClothingMode", EnumDefault: "PlayerChoice"),
            new("DressSkirtAccessoryOverride", "AssetId"),
            new("JacketAccessoryOverride", "AssetId"),
            new("LeftShoeAccessoryOverride", "AssetId"),
            new("LimitBounds", "Vector3", Components: [0, 0, 0]),
            new("PantsAccessoryOverride", "AssetId"),
            new("RightShoeAccessoryOverride", "AssetId"),
            new("ShirtAccessoryOverride", "AssetId"),
            new("ShortsAccessoryOverride", "AssetId"),
            new("SweaterAccessoryOverride", "AssetId"),
            new("TShirtAccessoryOverride", "AssetId")
        ],
        ["AvatarCollisionRules"] =
        [
            new("BodyPartsCollidableOnDeath", "Boolean"),
            new("CollisionMode", "Enum", EnumName: "AvatarSettingsCollisionMode", EnumDefault: "Default"),
            new("HitboxSize", "Vector3", Components: [2, 5.5f, 1]),
            new("SingleColliderSize", "Vector3", Components: [2, 3, 1]),
            new("TouchAndQueryDetectionMode", "Enum", EnumName: "AvatarSettingsTouchAndQueryDetectionMode", EnumDefault: "UseParts")
        ],
    };

    public Dictionary<string, long> AssetValues { get; set; } = new(StringComparer.Ordinal);
    public Dictionary<string, bool> BooleanValues { get; set; } = new(StringComparer.Ordinal);
    public Dictionary<string, string> EnumSelections { get; set; } = new(StringComparer.Ordinal);
    public Dictionary<string, float[]> ComponentValues { get; set; } = new(StringComparer.Ordinal);

    public static bool IsCategory(SceneNode? node) => node is not null && Fields.ContainsKey(node.Type);
    public static bool IsRuleNode(SceneNode? node) => node?.Type == "AvatarRules" || IsCategory(node);
    public static AvatarRuleField? Field(SceneNode node, string name) =>
        Fields.TryGetValue(node.Type, out var fields) ? fields.FirstOrDefault(field => field.Name.Equals(name, StringComparison.OrdinalIgnoreCase)) : null;
    public long GetAsset(string name) => AssetValues.GetValueOrDefault(name, -1);
    public bool GetBoolean(string name) => BooleanValues.GetValueOrDefault(name, true);
    public string GetEnum(AvatarRuleField field) => EnumSelections.GetValueOrDefault(field.Name, field.EnumDefault);
    public float[] GetComponents(AvatarRuleField field) => ComponentValues.TryGetValue(field.Name, out var components) ? components : field.Components is { } defaults ? [.. defaults] : [];
    public static bool IsAssetId(double number) => double.IsFinite(number) && number >= -1 && number <= 9007199254740991d && Math.Truncate(number) == number;
    public static bool IsEnumValue(AvatarRuleField field, string value) =>
        EnumValues.TryGetValue(field.EnumName, out var values) && values.Contains(value) && !value.StartsWith("Preview", StringComparison.Ordinal);
    public static bool IsValidComponents(AvatarRuleField field, float[] value) =>
        value.Length == (field.Kind == "NumberRange" ? 2 : 3) && value.All(v => float.IsFinite(v) && v >= 0)
        && (field.Kind != "NumberRange" || value[0] <= value[1])
        && (field.Name is not ("HitboxSize" or "SingleColliderSize") || value.All(v => v > 0));
    public static bool CanAddCategory(SceneNode source, SceneNode parent) =>
        IsCategory(source) && parent.Type == "AvatarRules" && source.Children.Count == 0
        && !parent.Children.Any(child => child.Type == source.Type && child.Id != source.Id);
    public static bool ValidRuleChildren(SceneNode node) => node.Children.All(IsCategory) && node.Children.All(child => child.Children.Count == 0)
        && node.Children.Select(child => child.Type).Distinct(StringComparer.Ordinal).Count() == node.Children.Count;
}

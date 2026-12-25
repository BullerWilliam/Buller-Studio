using System.Text;
using System.Text.Json.Serialization;

namespace BullerStudio.Models;

public sealed class GameProject
{
    public int FormatVersion { get; set; } = 1;
    public string Name { get; set; } = "Untitled Game";
    public ProjectSettings Settings { get; set; } = new();
    public SceneNode Workspace { get; set; } = new() { Id = "workspace", Type = "Workspace", Name = "Workspace", Children = [new SceneNode { Id = "workspace-terrain", Type = "Terrain", Name = "Terrain" }] };
    public SceneNode Players { get; set; } = new() { Id = "players", Type = "Players", Name = "Players" };
    public SceneNode Teams { get; set; } = new() { Id = "teams", Type = "Teams", Name = "Teams" };
    public List<string> CollisionGroupNames { get; set; } = ["Default"];
    public List<CollisionGroupPair> NonCollidableGroupPairs { get; set; } = [];
    public SceneNode Lighting { get; set; } = new() { Id = "lighting", Type = "Lighting", Name = "Lighting", Ambient = "#808080", ClockTime = 14, Children = [new SceneNode { Id = "sky-main", Type = "Sky", Name = "Sky" }] };
    public SceneNode SoundService { get; set; } = new() { Id = "sound-service", Type = "SoundService", Name = "SoundService" };
    public SceneNode ReplicatedStorage { get; set; } = new() { Id = "replicated-storage", Type = "ReplicatedStorage", Name = "ReplicatedStorage" };
    public SceneNode ReplicatedFirst { get; set; } = new() { Id = "replicated-first", Type = "ReplicatedFirst", Name = "ReplicatedFirst" };
    public SceneNode ServerScriptService { get; set; } = new() { Id = "server-script-service", Type = "ServerScriptService", Name = "ServerScriptService" };
    public SceneNode ServerStorage { get; set; } = new() { Id = "server-storage", Type = "ServerStorage", Name = "ServerStorage" };
    public SceneNode StarterPack { get; set; } = new() { Id = "starter-pack", Type = "StarterPack", Name = "StarterPack" };
    public SceneNode StarterPlayer { get; set; } = new() { Id = "starter-player", Type = "StarterPlayer", Name = "StarterPlayer", Children = [new SceneNode { Type = "Folder", Name = "StarterPlayerScripts" }, new SceneNode { Type = "Folder", Name = "StarterCharacterScripts" }] };
    public SceneNode LocalizationService { get; set; } = new() { Id = "localization-service", Type = "LocalizationService", Name = "LocalizationService" };
    public SceneNode MaterialService { get; set; } = new() { Id = "material-service", Type = "MaterialService", Name = "MaterialService" };
    public SceneNode TextChatService { get; set; } = new() { Id="text-chat-service",Type="TextChatService",Name="TextChatService",Children=[new SceneNode {Type="Folder",Name="TextChannels"},new SceneNode {Type="Folder",Name="TextChatCommands"}] };
    public SceneNode Gui { get; set; } = new() { Id = "gui", Type = "StarterGui", Name = "StarterGui", Children = [new SceneNode { Id = "screen-gui-main", Type = "ScreenGui", Name = "ScreenGui" }] };
    public List<ProjectAsset> Assets { get; set; } = [];
    public List<GameScript> Scripts { get; set; } = [];
    [JsonIgnore] public string ProjectPath { get; set; } = string.Empty;
    [JsonIgnore] public bool BuildIncluded { get; set; } = true;
}

public sealed class CollisionGroupPair
{
    public string Group0 { get; set; } = string.Empty;
    public string Group1 { get; set; } = string.Empty;
}

public sealed class PhysicalPropertiesData
{
    public float Density { get; set; } = .7f;
    public float Friction { get; set; } = .3f;
    public float Elasticity { get; set; } = .5f;
    public float FrictionWeight { get; set; } = 1;
    public float ElasticityWeight { get; set; } = 1;
    public float AcousticAbsorption { get; set; } = .5f;
}

public sealed class ProjectSettings
{
    public string Background { get; set; } = "#101522";
    public bool Shadows { get; set; } = true;
    public bool SnapToGrid { get; set; } = true;
    public float MoveSnapIncrement { get; set; } = 1;
    public float RotateSnapIncrement { get; set; } = 15;
    public float ScaleSnapIncrement { get; set; } = 1;
}

public sealed class DialogAuthoringData
{
    public string InitialPrompt { get; set; } = string.Empty;
    public string GoodbyeDialog { get; set; } = string.Empty;
    public bool GoodbyeChoiceActive { get; set; } = true;
    public string UserDialog { get; set; } = string.Empty;
    public string ResponseDialog { get; set; } = string.Empty;
    public string BehaviorType { get; set; } = "SinglePlayer";
    public string Purpose { get; set; } = "Quest";
    public string Tone { get; set; } = "Neutral";
    public float ConversationDistance { get; set; } = 25;
    public float TriggerDistance { get; set; }
    public float[] TriggerOffset { get; set; } = [0, 0, 0];
}

public sealed class LocalizationEntryData
{
    public string Key { get; set; } = string.Empty;
    public string Source { get; set; } = string.Empty;
    public string Context { get; set; } = string.Empty;
    public string Example { get; set; } = string.Empty;
    public Dictionary<string, string> Values { get; set; } = new(StringComparer.Ordinal);
}

public sealed class ExperienceInviteOptionsData
{
    public string InviteMessageId { get; set; } = string.Empty;
    public long InviteUser { get; set; }
    public string LaunchData { get; set; } = string.Empty;
    public string PromptMessage { get; set; } = string.Empty;

    public static bool IsValidLaunchData(string text) => text.EnumerateRunes().Count() <= 200;
    public static bool IsValidInviteUser(double value) => double.IsFinite(value) && value >= 0
        && value <= 9007199254740991d && Math.Truncate(value) == value;
}

public sealed class TeleportOptionsData
{
    public string ReservedServerId { get; set; } = string.Empty;
    public string VipServerId { get; set; } = string.Empty;
    public string ReservedServerAccessCode { get; set; } = string.Empty;
    public string ServerInstanceId { get; set; } = string.Empty;
    public bool ShouldReserveServer { get; set; }
    public bool ForcePublicServer { get; set; }
    public string? TeleportDataJson { get; set; }
}

public sealed class DepthOfFieldData
{
    public float FarIntensity { get; set; }
    public float NearIntensity { get; set; }
    public float FocusDistance { get; set; } = 10;
    public float InFocusRadius { get; set; }

    public static bool IsProperty(string name) =>
        name.ToLowerInvariant() is "farintensity" or "nearintensity" or "focusdistance" or "infocusradius";

    public float? Get(string name) => name.ToLowerInvariant() switch
    {
        "farintensity" => FarIntensity,
        "nearintensity" => NearIntensity,
        "focusdistance" => FocusDistance,
        "infocusradius" => InFocusRadius,
        _ => null
    };

    public bool TrySet(string name, double value)
    {
        if (!double.IsFinite(value)) return false;
        switch (name.ToLowerInvariant())
        {
            case "farintensity": FarIntensity = (float)Math.Clamp(value, 0, 1); return true;
            case "nearintensity": NearIntensity = (float)Math.Clamp(value, 0, 1); return true;
            case "focusdistance": FocusDistance = (float)Math.Clamp(value, 0, 1000000); return true;
            case "infocusradius": InFocusRadius = (float)Math.Clamp(value, 0, 1000000); return true;
            default: return false;
        }
    }

    public void Normalize()
    {
        FarIntensity = float.IsFinite(FarIntensity) ? Math.Clamp(FarIntensity, 0, 1) : 0;
        NearIntensity = float.IsFinite(NearIntensity) ? Math.Clamp(NearIntensity, 0, 1) : 0;
        FocusDistance = float.IsFinite(FocusDistance) ? Math.Clamp(FocusDistance, 0, 1000000) : 10;
        InFocusRadius = float.IsFinite(InFocusRadius) ? Math.Clamp(InFocusRadius, 0, 1000000) : 0;
    }
}

public sealed class SceneNode
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public AnimationBindingData? AnimationBinding { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? AnimationNodeId { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? AnimationNodeType { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public List<string>? AnimationInputPins { get; set; }
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Type { get; set; } = "Folder";
    public string Name { get; set; } = "Folder";
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public long AvatarEffectAssetId { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? AvatarEffectType { get; set; }
    public bool Archivable { get; set; } = true;
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? DataStoreMetadataJson { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public string? LocalizationSourceLocaleId { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public DialogAuthoringData? DialogAuthoring { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public List<LocalizationEntryData>? LocalizationEntries { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public ExperienceInviteOptionsData? ExperienceInviteOptions { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public TeleportOptionsData? TeleportOptions { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public DepthOfFieldData? DepthOfField { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? ColorGradingTonemapperPreset { get; set; }
    public float[] Position { get; set; } = [0, 0, 0];
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public bool? DataStoreUseCache { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public bool DataStoreAllScopes { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? DataStoreExperimentalFeaturesJson { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public AudioSearchOptionsData? AudioSearchOptions { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public ChatMessagePropertiesData? ChatMessageProperties { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public FaceControlsData? FaceControls { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public TextBoundsParametersData? TextBoundsParameters { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public HapticEffectData? HapticEffect { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public HumanoidDescriptionData? HumanoidDescription { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public HumanoidDescriptionData? LocalAppliedR6Description { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public CharacterMeshData? CharacterMesh { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public MaterialAuthoringData? MaterialAuthoring { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public Dictionary<string, string>? MaterialOverrides { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public Path2DData? Path2D { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public InputActionData? InputAction { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public InputActionLabelData? InputLabel { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public StyleRuleData? StyleRule { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public StyleQueryData? StyleQuery { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public IKControlData? IKControl { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public ControllerPartSensorData? ControllerPartSensor { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public BuoyancySensorData? BuoyancySensor { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public NavigationLinkData? NavigationLink { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public FollowRotationBoneBehaviorData? FollowRotationBoneBehavior { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public FollowTwistBoneBehaviorData? FollowTwistBoneBehavior { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public NavigationModifierData? NavigationModifier { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public NavigationGeneratorData? NavigationGenerator { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public LocalControllerData? LocalController { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public AnimationConstraintData? AnimationConstraint { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public LocalRigDescriptionData? LocalRigDescription { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public LocalWrapData? LocalWrap { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public LocalDragDetectorData? LocalDragDetector { get; set; }
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingNull)] public LocalChatData? LocalChat { get; set; }
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingNull)] public LocalTerrainRegionData? LocalTerrainRegion { get; set; }
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingNull)] public LocalTerrainAppearanceData? LocalTerrainAppearance {get;set;}
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingNull)] public LocalChatWindowData? LocalChatWindow { get; set; }
    [JsonIgnore] public List<LocalChatRow>? LocalChatHistory { get; set; }
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingNull)] public LocalAnimationPlayerData? LocalAnimationPlayer { get; set; }
    [JsonIgnore] public LocalAnimationPlayback? LocalAnimationPlayback { get; set; }

    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingNull)] public LocalAccoutrementData? LocalAccoutrement {get;set;}
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingDefault)] public bool LocalAccessoryWeld {get;set;}
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public LocalHandleAdornmentData? LocalHandleAdornment { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public LocalAudioGraphData? LocalAudioGraph { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public LocalAudioPlayerData? LocalAudioPlayer { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public LocalAdGuiData? LocalAdGui { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public AvatarRuleData? AvatarRule { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public StyleReferenceData? StyleReference { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public AvatarDescriptionPartData? AvatarDescriptionPart { get; set; }
    public bool HasModelPivot { get; set; }
    public string PrimaryPart { get; set; } = string.Empty;
    public float ModelScale { get; set; } = 1;
    public float[] PositionScale { get; set; } = [0, 0];
    public float[] AnchorPoint { get; set; } = [0, 0];
    public float[] PaddingLeft { get; set; } = [0, 0];
    public float[] PaddingTop { get; set; } = [0, 0];
    public float[] PaddingRight { get; set; } = [0, 0];
    public float[] PaddingBottom { get; set; } = [0, 0];
    public float Scale { get; set; } = 1;
    public float[] Rotation { get; set; } = [0, 0, 0];
    public float[]? BasePartPivotOffset { get; set; }
    public string ToolTip { get; set; } = string.Empty;
    public bool RequiresHandle { get; set; } = true;
    public bool CanBeDropped { get; set; } = true;
    public bool ManualActivationOnly { get; set; }
    public float[] GripPosition { get; set; } = [.95f, .15f, -.35f];
    public float[] GripRotation { get; set; } = [0, 0, 0];
    public bool VehicleSeatDisabled { get; set; }
    public bool VehicleSeatHeadsUpDisplay { get; set; } = true;
    public float VehicleSeatMaxSpeed { get; set; } = 25;
    public float VehicleSeatTorque { get; set; } = 10;
    public float VehicleSeatTurnSpeed { get; set; } = 1;
    [JsonIgnore] public float VehicleSeatThrottleFloat { get; set; }
    [JsonIgnore] public float VehicleSeatSteerFloat { get; set; }
    [JsonIgnore] public int VehicleSeatAreHingesDetected { get; set; }
    public float[] Size { get; set; } = [2, 2, 2];
    public float[] SizeScale { get; set; } = [0, 0];
    public string AutomaticSize { get; set; } = "None";
    public string SizeConstraint { get; set; } = "RelativeXY";
    private bool clipsDescendants = true;
    public bool ClipsDescendants { get => Type == "CanvasGroup" || clipsDescendants; set => clipsDescendants = value; }
    public string BorderColor3 { get; set; } = "#000000";
    public int BorderSizePixel { get; set; } = 1;
    public string GuiBorderMode { get; set; } = "Outline";
    public int ZIndex { get; set; } = 1;
    public int DisplayOrder { get; set; }
    public bool ResetOnSpawn { get; set; } = true;
    public int LayoutOrder { get; set; }
    public string Color { get; set; } = "#4E9DFF";
    public string FillColor { get; set; } = "#00BFFF";
    public string OutlineColor { get; set; } = "#FFFFFF";
    public string StartColor { get; set; } = "#FFFFFF";
    public string EndColor { get; set; } = "#FFFFFF";
    public float GradientRotation { get; set; }
    public float[] GradientOffset { get; set; } = [0, 0];
    public float GradientScale { get; set; } = 1;
    public string GradientTileMode { get; set; } = "Clamp";
    public string GradientType { get; set; } = "Linear";
    public float FillTransparency { get; set; } = .5f;
    public float OutlineTransparency { get; set; }
    public string Adornee { get; set; } = string.Empty;
    public float MaxDistance { get; set; }
    public bool AlwaysOnTop { get; set; }
    public float[] StudsOffset { get; set; } = [0, 0, 0];
    public float[] StudsOffsetWorldSpace { get; set; } = [0, 0, 0];
    public float PixelsPerStud { get; set; } = 50;
    public string SurfaceGuiSizingMode { get; set; } = "PixelsPerStud";
    public float[] SurfaceGuiCanvasSize { get; set; } = [800, 600];
    public float SurfaceGuiZOffset { get; set; }
    public string SurfaceColor3 { get; set; } = "#FFFFFF";
    public float SurfaceTransparency { get; set; } = 1;
    public float LineThickness { get; set; } = .05f;
    public string ViewportCurrentCameraId { get; set; } = string.Empty;
    public string ViewportAmbientColor { get; set; } = "#C8C8C8";
    public string ViewportLightColor { get; set; } = "#8C8C8C";
    public float[] ViewportLightDirection { get; set; } = [-1,-1,-1];
    public string Shape { get; set; } = "Block";
    public string SpecialMeshType { get; set; } = "Brick";
    public float[] SpecialMeshScale { get; set; } = [1, 1, 1];
    public float[] SpecialMeshOffset { get; set; } = [0, 0, 0];
    public float[] SpecialMeshVertexColor { get; set; } = [1, 1, 1];
    public string Face { get; set; } = "Front";
    public float StudsPerTileU { get; set; } = 2;
    public float StudsPerTileV { get; set; } = 2;
    public float OffsetStudsU { get; set; }
    public float OffsetStudsV { get; set; }
    public string Material { get; set; } = "Plastic";
    public float Transparency { get; set; }
    public string UiBlurStrength { get; set; } = "Heavy";
    public float BackgroundTransparency { get; set; }
    public float GroupTransparency { get; set; }
    public string GroupColor3 { get; set; } = "#FFFFFF";
    public float TextTransparency { get; set; }
    public string GuiTextStrokeColor3 { get; set; } = "#000000";
    public float GuiTextStrokeTransparency { get; set; } = 1;
    public float ImageTransparency { get; set; }
    [JsonIgnore] public LocalGuiImageFrame? LocalGuiImageFrame { get; set; }
    public float[] ImageRectOffset { get; set; } = [0, 0];
    public string ImageResampleMode { get; set; } = "Default";
    public float[] ImageTileSizeScale { get; set; } = [1,1];
    public float[] ImageTileSizeOffset { get; set; } = [0,0];
    public float[] ImageRectSize { get; set; } = [0, 0];
    public string ImageColor3 { get; set; } = "#FFFFFF";
    public string ScaleType { get; set; } = "Stretch";
    public float[] SliceCenter { get; set; } = [0, 0, 0, 0];
    public float SliceScale { get; set; } = 1;
    public string HoverImage { get; set; } = string.Empty;
    public string PressedImage { get; set; } = string.Empty;
    public bool Enabled { get; set; } = true;
    public string RunContext { get; set; } = "Legacy";
    public float Brightness { get; set; } = 1;
    public string Ambient { get; set; } = "#808080";
    public string FogColor { get; set; } = "#C0C0C0";
    public float FogStart { get; set; }
    public float FogEnd { get; set; } = 100000;
    public string AtmosphereDecay { get; set; } = "#607080";
    public string TintColor { get; set; } = "#FFFFFF";
    public float ColorCorrectionContrast { get; set; }
    public float ColorCorrectionSaturation { get; set; }
    public float Density { get; set; } = .3f;
    public float CloudCover { get; set; } = .5f;
    public float CloudDensity { get; set; } = .5f;
    public float Haze { get; set; }
    public float Glare { get; set; }
    public float Offset { get; set; }
    public float ClockTime { get; set; } = 14;
    public float Range { get; set; } = 16;
    public string SecondaryColor { get; set; } = "#FFE69A";
    public float EffectSize { get; set; } = 1;
    public float SunRaysIntensity { get; set; } = 0.01f;
    public float SunRaysSpread { get; set; } = 0.1f;
    public float BloomIntensity { get; set; } = 1;
    public float BloomThreshold { get; set; } = 1;
    public float Heat { get; set; } = 9;
    public float RiseVelocity { get; set; } = 1;
    public float Opacity { get; set; } = .5f;
    public float TimeScale { get; set; } = 1;
    public float Rate { get; set; } = 5;
    public List<ParticleNumberKeypoint> SizeSequence { get; set; } = [];
    public List<ParticleColorKeypoint> ColorSequence { get; set; } = [];
    public List<ParticleNumberKeypoint> TransparencySequence { get; set; } = [];
    public float[] SpeedRange { get; set; } = [5, 5];
    public float[] LifetimeRange { get; set; } = [5, 5];
    public float[] SpreadAngle { get; set; } = [0, 0];
    public string EmissionDirection { get; set; } = "Top";
    [JsonIgnore] public int PendingParticleEmits { get; set; }
    [JsonIgnore] public int ParticleClearVersion { get; set; }
    public float BlastRadius { get; set; } = 10;
    public float BlastPressure { get; set; } = 500000;
    public float DestroyJointRadiusPercent { get; set; } = 1;
    [JsonIgnore] public float ExplosionAge { get; set; } = -1;
    public float Angle { get; set; } = 45;
    public float[] ParticleAcceleration2D { get; set; } = [0, 0];
    public float[] ParticleEmissionOffset2D { get; set; } = [0, 0];
    public float[] ParticleEmissionSpread2D { get; set; } = [0, 0];
    public string ActionText { get; set; } = "Interact";
    public string ObjectText { get; set; } = string.Empty;
    public float HoldDuration { get; set; }
    public float MaxActivationDistance { get; set; } = 10;
    public float MaxIndicatorDistance { get; set; }
    public string KeyboardKeyCode { get; set; } = "E";
    public string GamepadKeyCode { get; set; } = "ButtonX";
    public bool ClickablePrompt { get; set; } = true;
    public string PromptStyle { get; set; } = "Default";
    public bool RequiresLineOfSight { get; set; } = true;
    public float Volume { get; set; } = .5f;
    public float PlaybackSpeed { get; set; } = 1;
    public float SoundServiceVolume { get; set; } = 1;
    public float SoundGroupVolume { get; set; } = 1;
    public string SoundGroupId { get; set; } = string.Empty;
    public float PitchShiftOctave { get; set; } = 1.25f;
    public float DistortionLevel { get; set; } = .5f;
    public float EqualizerLowGain { get; set; }
    public float EqualizerMidGain { get; set; }
    public float EqualizerHighGain { get; set; }
    public float ChorusDepth { get; set; } = .15f;
    public float ChorusMix { get; set; } = .5f;
    public float ChorusRate { get; set; } = .5f;
    public float CompressorAttack { get; set; } = .1f;
    public float CompressorGainMakeup { get; set; }
    public float CompressorRatio { get; set; } = 1;
    public float CompressorRelease { get; set; } = .1f;
    public float CompressorThreshold { get; set; }
    public string CompressorSideChainId { get; set; } = string.Empty;
    public float EchoDelay { get; set; } = 1;
    public float EchoFeedback { get; set; } = .5f;
    public float EchoDryLevel { get; set; }
    public float EchoWetLevel { get; set; } = 0;
    public float FlangeDepth { get; set; } = .45f;
    public float FlangeMix { get; set; } = .85f;
    public float FlangeRate { get; set; } = 5;
    public float TremoloDepth { get; set; } = 1;
    public float TremoloDuty { get; set; } = .5f;
    public float TremoloFrequency { get; set; } = 5;
    public float ReverbDecayTime { get; set; } = 1.5f;
    public float ReverbDensity { get; set; } = 1;
    public float ReverbDiffusion { get; set; } = 1;
    public float ReverbDryLevel { get; set; } = -6;
    public float ReverbWetLevel { get; set; }
    public bool Looped { get; set; }
    public bool Playing { get; set; }
    [JsonIgnore] public bool SoundPaused { get; set; }
    [JsonIgnore] public float SoundTimePosition { get; set; }
    public float VideoTimePosition { get; set; }
    [JsonIgnore] public float? SoundSeekTarget { get; set; }
    public float RollOffMinDistance { get; set; } = 10;
    public float RollOffMaxDistance { get; set; } = 100;
    public string RollOffMode { get; set; } = "InverseTapered";
    public string Part0 { get; set; } = string.Empty;
    public string Part1 { get; set; } = string.Empty;
    public float[] Part0OffsetPosition { get; set; } = [0, 0, 0];
    public float[] Part0OffsetRotation { get; set; } = [0, 0, 0];
    public float[] Part1OffsetPosition { get; set; } = [0, 0, 0];
    public float[] Part1OffsetRotation { get; set; } = [0, 0, 0];
    public float MotorDesiredAngle { get; set; }
    public float MotorMaxVelocity { get; set; }
    [JsonIgnore] public float MotorCurrentAngle { get; set; }
    public float[] MotorTransformPosition { get; set; } = [0, 0, 0];
    public float[] MotorTransformRotation { get; set; } = [0, 0, 0];
    public string Attachment0 { get; set; } = string.Empty;
    public string Attachment1 { get; set; } = string.Empty;
    public float[] Force { get; set; } = [0, 0, 0];
    public float[] BodyThrustForce { get; set; } = [0, 1, 0];
    public float[] BodyThrustLocation { get; set; } = [0, 0, 0];
    public float[] BodyVelocityTarget { get; set; } = [0, 0, 0];
    public float[] BodyVelocityMaxForce { get; set; } = [0, 0, 0];
    public float BodyVelocityP { get; set; } = 1250;
    public float[] BodyPositionTarget { get; set; } = [0, 0, 0];
    public float[] BodyPositionMaxForce { get; set; } = [0, 0, 0];
    public float BodyPositionP { get; set; } = 10000;
    public float BodyPositionD { get; set; } = 1000;
    public float[] BodyGyroTargetRotation { get; set; } = [0, 0, 0];
    public float[] BodyGyroMaxTorque { get; set; } = [0, 0, 0];
    public float BodyGyroP { get; set; } = 3000;
    public float BodyGyroD { get; set; } = 500;
    public float[] BodyAngularVelocityTarget { get; set; } = [0, 0, 0];
    public float[] BodyAngularVelocityMaxTorque { get; set; } = [0, 0, 0];
    public float BodyAngularVelocityP { get; set; } = 1250;
    public string RocketPropulsionTarget { get; set; } = string.Empty;
    public float[] RocketPropulsionTargetOffset { get; set; } = [0, 0, 0];
    public float RocketPropulsionTargetRadius { get; set; } = 4;
    public float RocketPropulsionCartoonFactor { get; set; } = .7f;
    public float RocketPropulsionMaxSpeed { get; set; } = 30;
    public float RocketPropulsionMaxThrust { get; set; } = 4000;
    public float[] RocketPropulsionMaxTorque { get; set; } = [400000, 400000, 0];
    public float RocketPropulsionThrustD { get; set; } = .001f;
    public float RocketPropulsionThrustP { get; set; } = 5;
    public float RocketPropulsionTurnD { get; set; } = 500;
    public float RocketPropulsionTurnP { get; set; } = 3000;
    [JsonIgnore] public bool RocketPropulsionActive { get; set; }
    [JsonIgnore] public bool RocketPropulsionReachedTarget { get; set; }
    public string RelativeTo { get; set; } = "World";
    public bool ApplyAtCenterOfMass { get; set; }
    public float LineForceMagnitude { get; set; } = 1000;
    public float LineForceMaxForce { get; set; } = 1000000;
    public bool LineForceInverseSquareLaw { get; set; }
    public bool LineForceReactionForceEnabled { get; set; }
    public float[] VectorVelocity { get; set; } = [0, 0, 0];
    public float[] LineDirection { get; set; } = [1, 0, 0];
    public float LineVelocity { get; set; }
    public float[] PlaneVelocity { get; set; } = [0, 0];
    public float[] PrimaryTangentAxis { get; set; } = [1, 0, 0];
    public float[] SecondaryTangentAxis { get; set; } = [0, 0, 1];
    public string VelocityConstraintMode { get; set; } = "Vector";
    public bool ForceLimitsEnabled { get; set; }
    public string ForceLimitMode { get; set; } = "Magnitude";
    public bool LinearVelocityReactionForceEnabled { get; set; } = true;
    public float[] MaxAxesForce { get; set; } = [1000, 1000, 1000];
    public float[] MaxPlanarAxesForce { get; set; } = [1000, 1000];
    public float MaxForce { get; set; } = 1000;
    public string AlignmentMode { get; set; } = "TwoAttachment";
    public float Responsiveness { get; set; } = 10;
    public float MaxVelocity { get; set; } = 100;
    public bool RigidityEnabled { get; set; }
    public bool ReactionForceEnabled { get; set; }
    public float[] AlignOrientationRotation { get; set; } = [0, 0, 0];
    public float[] AngularVelocityTarget { get; set; } = [0, 0, 0];
    public float[] TorqueTarget { get; set; } = [0, 0, 0];
    public float SpringDamping { get; set; } = 10;
    public float SpringFreeLength { get; set; } = 4;
    public bool SpringLimitsEnabled { get; set; }
    public float SpringMaxForce { get; set; } = 5000;
    public float SpringMaxLength { get; set; } = 10;
    public float SpringMinLength { get; set; }
    public float SpringStiffness { get; set; } = 100;
    [JsonIgnore] public float SpringCurrentLength { get; set; }
    public float TorsionSpringDamping { get; set; } = 10;
    public bool TorsionSpringLimitsEnabled { get; set; }
    public float TorsionSpringMaxAngle { get; set; } = 45;
    public float TorsionSpringMaxTorque { get; set; } = 10000;
    public float TorsionSpringRadius { get; set; } = .15f;
    public float TorsionSpringRestitution { get; set; }
    public float TorsionSpringStiffness { get; set; } = 100;
    public float TorsionSpringCoils { get; set; } = 3;
    [JsonIgnore] public float TorsionSpringCurrentAngle { get; set; }
    public bool BallSocketLimitsEnabled { get; set; }
    public float BallSocketUpperAngle { get; set; } = 45;
    public bool BallSocketTwistLimitsEnabled { get; set; }
    public float BallSocketTwistLowerAngle { get; set; } = -45;
    public float BallSocketTwistUpperAngle { get; set; } = 45;
    public float BallSocketMaxFrictionTorque { get; set; }
    public float BallSocketRadius { get; set; } = .15f;
    public float BallSocketRestitution { get; set; } = .2f;
    public bool UniversalLimitsEnabled { get; set; }
    public float UniversalMaxAngle { get; set; } = 45;
    public float UniversalRadius { get; set; } = .2f;
    public float UniversalRestitution { get; set; }
    public string HingeActuatorType { get; set; } = "None";
    public float HingeAngularResponsiveness { get; set; } = 45;
    public float HingeAngularSpeed { get; set; } = 10;
    public float HingeAngularVelocity { get; set; }
    [JsonIgnore] public float HingeCurrentAngle { get; set; }
    public bool HingeLimitsEnabled { get; set; }
    public float HingeLowerAngle { get; set; } = -45;
    public float HingeUpperAngle { get; set; } = 45;
    public float HingeMotorMaxAcceleration { get; set; } = 1000;
    public float HingeMotorMaxTorque { get; set; } = 10000;
    public float HingeRadius { get; set; } = .15f;
    public float HingeRestitution { get; set; }
    public float HingeServoMaxTorque { get; set; } = 10000;
    public float HingeTargetAngle { get; set; }
    public string PrismaticActuatorType { get; set; } = "None";
    [JsonIgnore] public float PrismaticCurrentPosition { get; set; }
    public bool PrismaticLimitsEnabled { get; set; }
    public float PrismaticLinearResponsiveness { get; set; } = 45;
    public float PrismaticLowerLimit { get; set; }
    public float PrismaticMotorMaxAcceleration { get; set; } = 1000;
    public float PrismaticMotorMaxForce { get; set; } = 10000;
    public float PrismaticRestitution { get; set; }
    public float PrismaticServoMaxForce { get; set; } = 10000;
    public float PrismaticSize { get; set; } = .15f;
    public float PrismaticSpeed { get; set; } = 10;
    public float PrismaticTargetPosition { get; set; }
    public float PrismaticUpperLimit { get; set; }
    public float PrismaticVelocity { get; set; }
    public float RopeLength { get; set; } = 10;
    public float RopeRestitution { get; set; }
    public bool RopeWinchEnabled { get; set; }
    public float RopeWinchForce { get; set; } = 10000;
    public float RopeWinchResponsiveness { get; set; } = 10;
    public float RopeWinchSpeed { get; set; } = 10;
    public float RopeWinchTarget { get; set; } = 5;
    [JsonIgnore] public float RopeCurrentLength { get; set; }
    public float RodLength { get; set; } = 10;
    public float RodLimitAngle0 { get; set; } = 45;
    public float RodLimitAngle1 { get; set; } = 45;
    public bool RodLimitsEnabled { get; set; }
    public float RodThickness { get; set; } = .1f;
    [JsonIgnore] public float RodCurrentDistance { get; set; }
    public float CylindricalInclinationAngle { get; set; }
    public bool CylindricalRotationAxisVisible { get; set; } = true;
    public float MaxTorque { get; set; } = 1000;
    public float MaxAngularVelocity { get; set; } = 100;
    public bool ReactionTorqueEnabled { get; set; }
    public float Width0 { get; set; } = .2f;
    public float Width1 { get; set; } = .2f;
    public float TrailLifetime { get; set; } = 2;
    public float TrailMinLength { get; set; } = .1f;
    public float TrailMaxLength { get; set; }
    public float TrailWidth { get; set; } = 1;
    public List<ParticleNumberKeypoint> TrailWidthSequence { get; set; } = [];
    public bool FaceCamera { get; set; }
    public string TextureMode { get; set; } = "Stretch";
    public float TextureLength { get; set; } = 1;
    [JsonIgnore] public int TrailClearVersion { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? LegacyAnnouncementText { get; set; }
    public string Text { get; set; } = "Text";
    public string PlaceholderText { get; set; } = string.Empty;
    public string PlaceholderColor3 { get; set; } = "#B3B3B3";
    public string TextColor { get; set; } = "#FFFFFF";
    public string TextTruncate { get; set; } = "None";
    public string GuiTextDirection { get; set; } = "Auto";
    public bool GuiRichText { get; set; }
    public float TextLineHeight { get; set; } = 1;
    public int MaxVisibleGraphemes { get; set; } = -1;
    public string TextXAlignment { get; set; } = "Center";
    public string TextYAlignment { get; set; } = "Center";
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public LocalFontFaceData? GuiFontFace { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? GuiFontLegacyName { get; set; }
    public bool MultiLine { get; set; }
    public bool TextWrapped { get; set; }
    public bool TextEditable { get; set; } = true;
    public bool ClearTextOnFocus { get; set; } = true;
    public string StrokeColor { get; set; } = "#FFFFFF";
    public float TextSize { get; set; } = 18;
    public bool TextScaled { get; set; }
    public float MinTextSize { get; set; } = 1;
    public float MaxTextSize { get; set; } = 1000;
    public float CornerRadius { get; set; }
    public float CornerRadiusScale { get; set; }
    public float[]? TopLeftRadius { get; set; }
    public float[]? TopRightRadius { get; set; }
    public float[]? BottomRightRadius { get; set; }
    public float[]? BottomLeftRadius { get; set; }
    public float[] ShadowBlurRadius { get; set; } = [0, 12];
    public float[] ShadowOffset { get; set; } = [0, 4];
    public float[] ShadowOffsetScale { get; set; } = [0, 0];
    public float[] ShadowSpread { get; set; } = [0, 0];
    public float[] ShadowSpreadScale { get; set; } = [0, 0];
    public bool ShadowInset { get; set; }
    public bool ShadowShowBehindParent { get; set; } = true;
    public string ShadowMode { get; set; } = "Shape";
    public float StrokeThickness { get; set; } = 1;
    public string StrokeSizingMode { get; set; } = "FixedSize";
    public string StrokeBorderPosition { get; set; } = "Outer";
    public float[] StrokeBorderOffset { get; set; } = [0,0];
    public string StrokeApplyMode { get; set; } = "Contextual";
    public string StrokeLineJoinMode { get; set; } = "Round";
    public float LayoutSpacing { get; set; }
    public float ListPaddingScale { get; set; }
    public bool ListWraps { get; set; }
    public string HorizontalFlex { get; set; } = "None";
    public string VerticalFlex { get; set; } = "None";
    public string GridStartCorner { get; set; } = "TopLeft";
    public float[] CellSize { get; set; } = [100, 100];
    public float[] CellSizeScale { get; set; } = [0, 0];
    public float[] CellPadding { get; set; } = [0, 0];
    public float[] CellPaddingScale { get; set; } = [0, 0];
    public float[] CanvasPosition { get; set; } = [0, 0];
    public float[] CanvasSize { get; set; } = [0, 0];
    public float[] CanvasSizeScale { get; set; } = [0, 0];
    public string AutomaticCanvasSize { get; set; } = "None";
    public int ScrollBarThickness { get; set; } = 12;
    public string VerticalScrollBarPosition { get; set; } = "Right";
    public string VerticalScrollBarInset { get; set; } = "None";
    public string HorizontalScrollBarInset { get; set; } = "None";
    public float ScrollBarImageTransparency { get; set; }
    public string ScrollBarImageColor3 { get; set; } = "#FFFFFF";
    public bool ScrollingEnabled { get; set; } = true;
    public string ScrollingDirection { get; set; } = "XY";
    public string FillDirection { get; set; } = "Horizontal";
    public int FillDirectionMaxCells { get; set; }
    public int TableColumns { get; set; } = 2;
    public float[] TablePaddingScale { get; set; } = [0, 0];
    public float[] TablePadding { get; set; } = [0, 0];
    public string TableMajorAxis { get; set; } = "RowMajor";
    public float AspectRatio { get; set; } = 1;
    public string AspectType { get; set; } = "FitWithinMaxSize";
    public string DominantAxis { get; set; } = "Width";
    public float[] MinSize { get; set; } = [0, 0];
    public float[] MaxSize { get; set; } = [1000000, 1000000];
    public string LayoutDirection { get; set; } = "Vertical";
    public string HorizontalAlignment { get; set; } = "Left";
    public string VerticalAlignment { get; set; } = "Top";
    public string SortOrder { get; set; } = "LayoutOrder";
    public int CurrentPageIndex { get; set; } = 1;
    public bool Animated { get; set; } = true;
    public float TweenTime { get; set; } = 1;
    public string EasingStyle { get; set; } = "Cubic";
    public string EasingDirection { get; set; } = "Out";
    [JsonIgnore] public bool LocalPageTransitionActive { get; set; }
    [JsonIgnore] public int LocalPageTransitionFromIndex { get; set; }
    [JsonIgnore] public int LocalPageTransitionToIndex { get; set; }
    [JsonIgnore] public float LocalPageTransitionProgress { get; set; }
    [JsonIgnore] public int LocalPageTransitionDirection { get; set; }
    [JsonIgnore] public string? LocalPageTransitionFromId { get; set; }
    [JsonIgnore] public string? LocalPageTransitionToId { get; set; }
    public bool Circular { get; set; }
    public bool ScrollWheelInputEnabled { get; set; } = true;
    public bool TouchInputEnabled { get; set; } = true;
    public bool GamepadInputEnabled { get; set; } = true;
    public string FlexMode { get; set; } = "None";
    public float GrowRatio { get; set; }
    public float ShrinkRatio { get; set; }
    public string ItemLineAlignment { get; set; } = "Automatic";
    public bool Visible { get; set; } = true;
    public bool GuiInteractable { get; set; } = true;
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public bool? GuiActive { get; set; }
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingNull)] public bool? GuiSelectable { get; set; }
    public int GuiSelectionOrder { get; set; }
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingDefault)] public bool GuiSelectionGroup { get; set; }
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingNull)] public HashSet<string>? GuiSelectionStops { get; set; }
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingNull)] public Dictionary<string,string>? GuiDirectionLinks { get; set; }
    public string GuiDragStyle { get; set; } = "TranslatePlane";
    public float[] GuiDragAxis { get; set; } = [1,0];
    public string GuiDragResponseStyle { get; set; } = "Offset";
    public float[] GuiDragTranslationScale { get; set; } = [0,0];
    public float[] GuiDragTranslationOffset { get; set; } = [0,0];
    public float[] GuiDragMinScale { get; set; } = [0,0];
    public float[] GuiDragMinOffset { get; set; } = [0,0];
    public float[] GuiDragMaxScale { get; set; } = [0,0];
    public float[] GuiDragMaxOffset { get; set; } = [0,0];
    public bool AutoButtonColor { get; set; } = true;
    public string SkyboxFront { get; set; } = string.Empty;
    public string SkyboxBack { get; set; } = string.Empty;
    public string SkyboxLeft { get; set; } = string.Empty;
    public string SkyboxRight { get; set; } = string.Empty;
    public string SkyboxTop { get; set; } = string.Empty;
    public string SkyboxBottom { get; set; } = string.Empty;
    public bool Anchored { get; set; } = true;
    public bool Massless { get; set; }
    public PhysicalPropertiesData? CustomPhysicalProperties { get; set; }
    public bool CanCollide { get; set; } = true;
    public bool CanTouch { get; set; } = true;
    public bool CanQuery { get; set; } = true;
    public string CollisionGroup { get; set; } = "Default";
    public float[] Velocity { get; set; } = [0, 0, 0];
    [JsonIgnore] public float[] AssemblyAngularVelocity { get; set; } = [0, 0, 0];
    public bool CastShadow { get; set; } = true;
    public float Reflectance { get; set; }
    public float Gravity { get; set; } = 24;
    public float FallenPartsDestroyHeight { get; set; } = -500;
    public bool AutoManageCharacter { get; set; } = true;
    public bool TouchesUseCollisionGroups { get; set; }
    public string PathfindingModifierLabel { get; set; } = string.Empty;
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public float? NavigationAgentHeight { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public float? NavigationAgentRadius { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public float? NavigationAgentMaxSlopeAngle { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public float? NavigationAgentMaxStepHeight { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? NavigationSupportedMaterials { get; set; }
    public bool PathfindingPassThrough { get; set; }
    public string PathfindingLinkLabel { get; set; } = string.Empty;
    public bool PathfindingLinkBidirectional { get; set; } = true;
    public string Character { get; set; } = string.Empty;
    public string Team { get; set; } = string.Empty;
    public string TeamColor { get; set; } = "#E53935";
    public bool AutoAssignable { get; set; } = true;
    public string HeadColor3 { get; set; } = "#E3B98A";
    public string TorsoColor3 { get; set; } = "#3973CF";
    public string LeftArmColor3 { get; set; } = "#E3B98A";
    public string RightArmColor3 { get; set; } = "#E3B98A";
    public string LeftLegColor3 { get; set; } = "#343B58";
    public string RightLegColor3 { get; set; } = "#343B58";
    public bool Neutral { get; set; } = true;
    public bool AllowTeamChangeOnTouch { get; set; } = true;
    public float Duration { get; set; } = 10;
    public string Occupant { get; set; } = string.Empty;
    public float Health { get; set; } = 100;
    public float MaxHealth { get; set; } = 100;
    public float WalkSpeed { get; set; } = 7.5f;
    public float JumpPower { get; set; } = 10;
    public float JumpHeight { get; set; } = 7.2f;
    public bool Jump { get; set; }
    public bool PlatformStand { get; set; }
    public bool UseJumpPower { get; set; } = true;
    public bool AutoRotate { get; set; } = true;
    public float CameraMinZoomDistance { get; set; } = 2;
    public float CameraMaxZoomDistance { get; set; } = 100;
    public bool BooleanValue { get; set; }
    public long IntegerValue { get; set; }
    public double NumberValue { get; set; }
    public double MinValue { get; set; }
    public double MaxValue { get; set; } = 100;
    public string StringValueText { get; set; } = string.Empty;
    public float[] Vector2Value { get; set; } = [0, 0];
    public static float[] IdentityCFrame() => [0, 0, 0, 1, 0, 0, 0, 1, 0, 0, 0, 1];
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public float[]? CFrameValue { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public float[]? RayValue { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int BrickColorNumber { get; set; }
    public float[] Vector3Value { get; set; } = [0, 0, 0];
    public string Color3Value { get; set; } = "#000000";
    public string ObjectValueId { get; set; } = string.Empty;
    public Dictionary<string, SceneAttributeValue> Attributes { get; set; } = new(StringComparer.Ordinal);
    public List<string> Tags { get; set; } = [];
    public string Asset { get; set; } = string.Empty;
    public string AnimationId { get; set; } = string.Empty;
    // Local authoring state for StateMachineTransitionDefinition. Roblox exposes
    // these as Instance references, so IDs keep the persisted project graph
    // stable while the runtime resolves them to live tables.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? StateMachineFromId { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? StateMachineToId { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int StateMachinePriority { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? StateMachineTransitionId { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public List<MarkerCurvePoint>? MarkerCurvePoints { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? KeyframeMarkerValue { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public CompositeCurveType CompositeCurveType { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public CurveRotationOrder EulerCurveOrder { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public List<ValueCurveKeyData>? ValueCurveKeys { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public List<FloatCurveKeyData>? FloatCurveKeys { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public List<RotationCurveKeyData>? RotationCurveKeys { get; set; }
    public float KeyframeTime { get; set; }
    public bool KeyframeSequenceLooped { get; set; }
    public string KeyframeSequencePriority { get; set; } = "Core";
    public float PoseWeight { get; set; } = 1;
    public string PoseEasingStyle { get; set; } = "Linear";
    public string PoseEasingDirection { get; set; } = "In";
    public string ShirtTemplate { get; set; } = string.Empty;
    public string PantsTemplate { get; set; } = string.Empty;
    public string Graphic { get; set; } = string.Empty;
    public string ClothingColor3 { get; set; } = "#FFFFFF";
    public string Video { get; set; } = string.Empty;
    public string Texture { get; set; } = string.Empty;
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public LocalObjFactoryData? LocalObjFactory { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public bool SurfaceAppearanceFactoryMapsLocked { get; set; }
    public string SurfaceAppearanceColorMap { get; set; } = string.Empty;
    public string SurfaceAppearanceNormalMap { get; set; } = string.Empty;
    public string SurfaceAppearanceRoughnessMap { get; set; } = string.Empty;
    public string SurfaceAppearanceMetalnessMap { get; set; } = string.Empty;
    public string SurfaceAppearanceEmissiveMask { get; set; } = string.Empty;
    public string SurfaceAppearanceEmissiveTint { get; set; } = "#FFFFFF";
    public float SurfaceAppearanceEmissiveStrength { get; set; } = 1;
    public string SurfaceAppearanceColor { get; set; } = "#FFFFFF";
    public string CameraMode { get; set; } = "Custom";
    public string Subject { get; set; } = string.Empty;
    public float FieldOfView { get; set; } = 55;
    public List<SceneNode> Children { get; set; } = [];
    [JsonIgnore] public bool IsExplorerVisible { get; set; } = true;
    [JsonIgnore] public bool IsExplorerSelected { get; set; }
}

public sealed record ParticleNumberKeypoint(float Time, float Value, float Envelope = 0);
public sealed record ParticleColorKeypoint(float Time, string Value);

public sealed class SceneAttributeValue
{
    public string Type { get; set; } = "String";
    public string StringValue { get; set; } = string.Empty;
    public bool BooleanValue { get; set; }
    public double NumberValue { get; set; }
    public float[] Vector3Value { get; set; } = [0, 0, 0];
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public float[]? Components { get; set; }
    public string Color3Value { get; set; } = "#000000";
}

public sealed class ProjectAsset
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = string.Empty;
    public string RelativePath { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public long Size { get; set; }
}

public sealed class GameScript
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = "Script";
    public string Source { get; set; } = "print('Hello from Lua X')";
}

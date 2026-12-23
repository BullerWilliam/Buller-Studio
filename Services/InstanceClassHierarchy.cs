using BullerStudio.Models;

namespace BullerStudio.Services;

internal static class InstanceClassHierarchy
{
    internal static bool IsA(SceneNode node, string className) => className switch
    {
        "Instance" => true,
        "FaceControls" => FaceControlsData.IsFaceControls(node),
        "Message" => node.Type is "Message" or "Hint",
        "TextChatMessageProperties" => node.Type is "TextChatMessageProperties" or "BubbleChatMessageProperties",
        "AnimationClip" => node.Type is "KeyframeSequence" or "CurveAnimation",
        "WorldRoot" => node.Type is "Workspace" or "WorldModel",
        "Model" => node.Type is "Workspace" or "Model" or "WorldModel",
        "PVInstance" => node.Type is "Workspace" or "Model" or "WorldModel" or "Camera" or "Terrain" || SceneNodeTypes.IsBasePart(node),
        "BaseRemoteEvent" => node.Type is "RemoteEvent" or "UnreliableRemoteEvent",
        "RemoteEvent" => node.Type == "RemoteEvent",
        "UnreliableRemoteEvent" => node.Type == "UnreliableRemoteEvent",
        "Accoutrement" => node.Type == "Accessory",
        "Attachment" => SceneNodeTypes.IsAttachment(node),
        "Clothing" => node.Type is "Shirt" or "Pants",
        "CharacterAppearance" => node.Type is "BodyColors" or "Shirt" or "Pants" or "ShirtGraphic",
        "BodyMover" => node.Type is "BodyForce" or "BodyThrust" or "BodyVelocity" or "BodyPosition" or "BodyGyro" or "BodyAngularVelocity" or "RocketPropulsion",
        "JointInstance" => node.Type is "Weld" or "Motor6D",
        "Constraint" => node.Type is "WeldConstraint" or "NoCollisionConstraint" or "VectorForce" or "LineForce" or "Torque" or "SpringConstraint" or "TorsionSpringConstraint" or "RopeConstraint" or "RodConstraint" or "BallSocketConstraint" or "HingeConstraint" or "PrismaticConstraint" or "CylindricalConstraint" or "PlaneConstraint" or "UniversalConstraint" or "RigidConstraint" or "LinearVelocity" or "AlignPosition" or "AlignOrientation" or "AngularVelocity",
        "SlidingBallConstraint" => node.Type is "PrismaticConstraint" or "CylindricalConstraint",
        "BasePart" => SceneNodeTypes.IsBasePart(node) || node.Type == "Terrain",
        "PartOperation" => node.Type == "UnionOperation",
        "Light" => SceneNodeTypes.IsLight(node),
        "PostEffect" => SceneNodeTypes.IsPostEffectClass(node),
        "SoundEffect" => node.Type is "PitchShiftSoundEffect" or "DistortionSoundEffect" or "EqualizerSoundEffect" or "ChorusSoundEffect" or "CompressorSoundEffect" or "EchoSoundEffect" or "FlangeSoundEffect" or "TremoloSoundEffect" or "ReverbSoundEffect",
        "PoseBase" => node.Type is "Pose" or "NumberPose",
        "ValueBase" => SceneNodeTypes.IsValueObject(node),
        "GuiBase3d" => node.Type is "SelectionBox" or "SelectionSphere",
        "BasePlayerGui" => node.Type == "PlayerGui",
        "BasePlayerScripts" => node.Type == "PlayerScripts",
        "InstanceAdornment" => node.Type == "SelectionBox",
        "PVAdornment" => node.Type == "SelectionSphere",
        "UIBase" or "UIComponent" => node.Type is "UICorner" or "UIOutline" or "UIStroke" or "UIGradient" or "UIShadow" or "UIPadding" or "UIScale" or "UIListLayout" or "UIGridLayout" or "UITableLayout" or "UIPageLayout" or "UIAspectRatio" or "UIAspectRatioConstraint" or "UISizeConstraint" or "UITextSizeConstraint" or "UIFlexItem" or "UIDragDetector",
        "UILayout" or "UIGridStyleLayout" => node.Type is "UIListLayout" or "UIGridLayout" or "UIPageLayout" or "UITableLayout",
        "UIConstraint" => node.Type is "UIAspectRatioConstraint" or "UIAspectRatio" or "UISizeConstraint" or "UITextSizeConstraint",
        "GuiButton" => node.Type is "ImageButton" or "TextButton",
        "SurfaceGuiBase" => node.Type == "SurfaceGui",
        "GuiBase" => IsA(node, "GuiBase2d") || IsA(node, "GuiBase3d"),
        "LuaSourceContainer" => node.Type is "Script" or "LocalScript" or "ModuleScript",
        "BaseScript" => node.Type is "Script" or "LocalScript",
        "FaceInstance" or "Decal" => node.Type is "Decal" or "Texture",
        "DataModelMesh" => node.Type is "SpecialMesh" or "FileMesh" or "BlockMesh" or "CylinderMesh",
        "FileMesh" => node.Type is "FileMesh" or "SpecialMesh",
        "BevelMesh" => node.Type is "BlockMesh" or "CylinderMesh",
        "GuiObject" => node.Type is "Frame" or "CanvasGroup" or "UICanvasGroup" or "ScrollingFrame" or "ViewportFrame" or "VideoFrame" or "ImageLabel" or "ImageButton" or "TextLabel" or "TextButton" or "TextBox",
        "GuiBase2d" => node.Type is "ScreenGui" or "BillboardGui" or "SurfaceGui" or "Frame" or "CanvasGroup" or "UICanvasGroup" or "ScrollingFrame" or "ViewportFrame" or "VideoFrame" or "ImageLabel" or "ImageButton" or "TextLabel" or "TextButton" or "TextBox",
        "LayerCollector" => node.Type is "ScreenGui" or "BillboardGui" or "SurfaceGui",
        _ => node.Type == className
    };
}

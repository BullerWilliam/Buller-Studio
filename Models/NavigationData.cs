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

/// <summary>Authored state for a NavigationModifier instance.</summary>
public sealed class NavigationModifierData
{
    public float ClearanceScale { get; set; } = 1f;
    public string Label { get; set; } = string.Empty;
    public string Mode { get; set; } = "Obstacle";

    public void Normalize()
    {
        ClearanceScale = float.IsFinite(ClearanceScale) ? Math.Max(0, ClearanceScale) : 1f;
        Label ??= string.Empty;
        if (Label.Length > 4096) Label = Label[..4096];
        Mode = Mode is "Obstacle" or "Ignored" or "Excluded" ? Mode : "Obstacle";
    }
}

/// <summary>Locally authored NavigationGenerator state. No mesh generation solver is implied.</summary>
public sealed class NavigationGeneratorData
{
    public float[] CFrame { get; set; } = SceneNode.IdentityCFrame();
    public bool Enabled { get; set; } = true;
    public string GenerationScope { get; set; } = "All";
    public int Radius { get; set; } = 32;

    public void Normalize()
    {
        if (CFrame.Length != 12 || CFrame.Any(v => !float.IsFinite(v))) CFrame = SceneNode.IdentityCFrame();
        Enabled = Enabled;
        GenerationScope = GenerationScope is "All" or "Include" or "Agent" ? GenerationScope : "All";
        Radius = Math.Clamp(Radius, 0, 2048);
    }
}

/// <summary>Authored state for a FollowRotationBoneBehavior; no local bone solver is implied.</summary>
public sealed class FollowRotationBoneBehaviorData
{
    public bool CounterRotate { get; set; }
    public string DriverId { get; set; } = string.Empty;
    public float Weight { get; set; } = .5f;

    public void Normalize()
    {
        DriverId ??= string.Empty;
        Weight = float.IsFinite(Weight) ? Math.Clamp(Weight, 0, 1) : .5f;
    }
}

/// <summary>Authored state for FollowTwistBoneBehavior; no local bone solver is implied.</summary>
public sealed class FollowTwistBoneBehaviorData
{
    public string Axis { get; set; } = "X";
    public string AxisMode { get; set; } = "Local";
    public bool CounterRotate { get; set; }
    public string DriverId { get; set; } = string.Empty;
    public string EndBoneId { get; set; } = string.Empty;
    public string StartBoneId { get; set; } = string.Empty;
    public float Weight { get; set; } = .5f;

    public void Normalize()
    {
        Axis = Axis is "X" or "Y" or "Z" ? Axis : "X";
        AxisMode = AxisMode is "Local" or "Follower" or "StartToEndBone" ? AxisMode : "Local";
        DriverId ??= string.Empty; EndBoneId ??= string.Empty; StartBoneId ??= string.Empty;
        Weight = float.IsFinite(Weight) ? Math.Clamp(Weight, 0, 1) : .5f;
    }
}

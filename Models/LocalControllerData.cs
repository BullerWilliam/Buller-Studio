namespace BullerStudio.Models;

public sealed class LocalControllerData
{
    public static readonly string[] ControllerTypes = ["GroundController", "AirController", "ClimbController", "SwimController"];
    public static readonly string[] ManagerReferences = ["ActiveController", "RootPart", "GroundSensor", "ClimbSensor"];
    public static readonly string[] ManagerVectors = ["MovingDirection", "FacingDirection", "UpDirection"];
    public static readonly IReadOnlyDictionary<string, string[]> NumericProperties = new Dictionary<string, string[]>(StringComparer.Ordinal)
    {
        ["ControllerManager"] = ["BaseMoveSpeed", "BaseTurnSpeed"],
        ["GroundController"] = ["MoveSpeedFactor", "AccelerationLean", "AccelerationTime", "BalanceMaxTorque", "BalanceSpeed", "DecelerationTime", "Friction", "FrictionWeight", "GroundOffset", "StandForce", "StandSpeed", "TurnSpeedFactor"],
        ["AirController"] = ["MoveSpeedFactor", "BalanceMaxTorque", "BalanceSpeed", "MoveMaxForce", "TurnMaxTorque", "TurnSpeedFactor"],
        ["ClimbController"] = ["MoveSpeedFactor", "AccelerationTime", "BalanceMaxTorque", "BalanceSpeed", "MoveMaxForce"],
        ["SwimController"] = ["MoveSpeedFactor", "AccelerationTime", "PitchMaxTorque", "PitchSpeedFactor", "RollMaxTorque", "RollSpeedFactor"]
    };
    public static readonly string[] ControllerBooleans = ["BalanceRigidityEnabled"];
    public static readonly string[] AirBooleans = ["BalanceRigidityEnabled", "MaintainAngularMomentum", "MaintainLinearMomentum"];
    public Dictionary<string, string> ReferenceIds { get; set; } = new(StringComparer.Ordinal);
    public Dictionary<string, float> Numbers { get; set; } = new(StringComparer.Ordinal);
    public Dictionary<string, bool> Booleans { get; set; } = new(StringComparer.Ordinal);
    public Dictionary<string, float[]> Vectors { get; set; } = new(StringComparer.Ordinal);

    public static bool IsController(SceneNode? node) => node is not null && ControllerTypes.Contains(node.Type);
    public static bool IsControllerNode(SceneNode? node) => node is not null && (node.Type == "ControllerManager" || IsController(node));
    public static string[] BooleanProperties(SceneNode node) => node.Type == "AirController" ? AirBooleans : IsController(node) ? ControllerBooleans : [];
    public static string[] Properties(SceneNode node) => node.Type == "ControllerManager"
        ? [.. NumericProperties[node.Type], .. ManagerReferences, .. ManagerVectors]
        : IsController(node) ? [.. NumericProperties[node.Type], .. BooleanProperties(node), "Active"] : [];
    public static bool ValidReference(string property, SceneNode value) => property switch
    {
        "ActiveController" => IsController(value),
        "RootPart" => SceneNodeTypes.IsBasePart(value),
        "GroundSensor" or "ClimbSensor" => value.Type == "ControllerPartSensor",
        _ => false
    };

    private static float DefaultNumber(string property) => property switch
    {
        "BaseMoveSpeed" => 16, "BaseTurnSpeed" => 8, "MoveSpeedFactor" or "TurnSpeedFactor" or "PitchSpeedFactor" or "RollSpeedFactor" => 1,
        "AccelerationTime" or "DecelerationTime" => .1f, "Friction" => .3f, "FrictionWeight" => 1,
        _ => 0
    };
    public float GetNumber(string property) => Numbers.GetValueOrDefault(property, DefaultNumber(property));
    public bool TrySetNumber(string property, double value)
    {
        if (!double.IsFinite(value) || Math.Abs(value) > float.MaxValue || property != "AccelerationLean" && value < 0) return false;
        Numbers[property] = (float)value;
        return true;
    }

    public bool GetBoolean(string property) => Booleans.GetValueOrDefault(property);
    public float[] GetVector(string property) => Vectors.TryGetValue(property, out var value) ? value : property switch
    {
        "FacingDirection" => [0, 0, -1], "UpDirection" => [0, 1, 0], _ => [0, 0, 0]
    };

    public bool TrySetVector(string property, float[] value)
    {
        if (!ManagerVectors.Contains(property) || value.Length != 3 || !value.All(float.IsFinite)) return false;
        double length = Math.Sqrt(value.Sum(component => (double)component * component));
        if (property != "MovingDirection" && length == 0) return true;
        Vectors[property] = length > 0 && (property != "MovingDirection" || length > 1)
            ? value.Select(component => (float)(component / length)).ToArray() : [.. value];
        return true;
    }

    public static bool CanParent(SceneNode source, string? parentType)
    {
        if (source.Type == "ControllerManager")
            return parentType is "Workspace" or "Folder" or "Configuration" or "Model" or "Actor" or "ReplicatedStorage" or "ReplicatedFirst" or "ServerStorage" or "ServerScriptService"
                && source.Children.All(child => IsController(child) && child.Children.Count == 0);
        return IsController(source) && parentType == "ControllerManager" && source.Children.Count == 0;
    }
}

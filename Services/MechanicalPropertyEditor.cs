using System.Globalization;
using BullerStudio.Models;

namespace BullerStudio.Services;

internal static class MechanicalPropertyEditor
{
    internal static string? Format(SceneNode node, string property) => (node.Type, property) switch
    {
        ("VehicleSeat", "MaxSpeed") => node.VehicleSeatMaxSpeed.ToString(CultureInfo.InvariantCulture),
        ("VehicleSeat", "Torque") => node.VehicleSeatTorque.ToString(CultureInfo.InvariantCulture),
        ("VehicleSeat", "TurnSpeed") => node.VehicleSeatTurnSpeed.ToString(CultureInfo.InvariantCulture),
        ("Tool", "GripPosition") => FormatVector(node.GripPosition),
        ("Tool", "GripRotation") => FormatVector(node.GripRotation),
        _ => null
    };

    private static string FormatVector(float[] values) =>
        string.Join(", ", values.Select(value => value.ToString("G9", CultureInfo.InvariantCulture)));

    internal static bool TryApply(SceneNode node, string property, string input, out bool changed)
    {
        changed = false;
        if (Format(node, property) is null) return false;
        if (node.Type == "Tool")
        {
            var tokens = input.Split([',', ' '], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            var values = new float[3];
            if (tokens.Length != values.Length ||
                !tokens.Select((token, index) => float.TryParse(token, NumberStyles.Float, CultureInfo.InvariantCulture, out values[index]) && float.IsFinite(values[index])).All(valid => valid)) return false;
            if (property == "GripRotation")
                for (var index = 0; index < values.Length; index++) values[index] = Math.Clamp(values[index], -360000, 360000);
            changed = !values.SequenceEqual(property == "GripPosition" ? node.GripPosition : node.GripRotation);
            if (changed)
            {
                if (property == "GripPosition") node.GripPosition = values;
                else node.GripRotation = values;
            }
            return true;
        }

        if (!float.TryParse(input, NumberStyles.Float, CultureInfo.InvariantCulture, out var value) || !float.IsFinite(value)) return false;
        switch (property)
        {
            case "MaxSpeed":
                value = Math.Clamp(value, 0, 10000);
                changed = node.VehicleSeatMaxSpeed != value;
                if (changed) node.VehicleSeatMaxSpeed = value;
                break;
            case "Torque":
                value = Math.Clamp(value, 0, 1000000);
                changed = node.VehicleSeatTorque != value;
                if (changed) node.VehicleSeatTorque = value;
                break;
            case "TurnSpeed":
                value = Math.Clamp(value, 0, 1000);
                changed = node.VehicleSeatTurnSpeed != value;
                if (changed) node.VehicleSeatTurnSpeed = value;
                break;
        }
        return true;
    }
}

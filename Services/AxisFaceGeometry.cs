using System.Numerics;

namespace BullerStudio.Services;

internal static class AxisFaceGeometry
{
    internal static readonly string[] AxisNames = ["X", "Y", "Z"];
    internal static readonly string[] FaceNames = ["Right", "Top", "Back", "Left", "Bottom", "Front"];

    internal static bool TryAxis(string name, out Vector3 unit)
    {
        var index = Array.IndexOf(AxisNames, name);
        unit = index switch { 0 => Vector3.UnitX, 1 => Vector3.UnitY, 2 => Vector3.UnitZ, _ => Vector3.Zero };
        return index >= 0;
    }

    internal static bool TryFace(string name, out Vector3 unit)
    {
        var index = Array.IndexOf(FaceNames, name);
        if (index < 0) { unit = Vector3.Zero; return false; }
        TryAxis(AxisNames[index % 3], out unit);
        if (index >= 3) unit = -unit;
        return true;
    }

    internal static bool TryMask(IEnumerable<string> names, bool axes, out int mask)
    {
        mask = 0;
        var count = 0;
        foreach (var name in names)
        {
            if (axes && ++count > 6) return false;
            var index = Array.IndexOf(FaceNames, name);
            if (index >= 0) { mask |= 1 << (axes ? index % 3 : index); continue; }
            if (!axes || (index = Array.IndexOf(AxisNames, name)) < 0) return false;
            mask |= 1 << index;
        }
        return true;
    }
}

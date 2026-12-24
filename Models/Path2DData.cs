namespace BullerStudio.Models;

public sealed class Path2DPointData
{
    public float[] Position { get; set; } = [0, 0, 0, 0];
    public float[] LeftTangent { get; set; } = [0, 0, 0, 0];
    public float[] RightTangent { get; set; } = [0, 0, 0, 0];

    public Path2DPointData Copy() => new() { Position = [.. Position], LeftTangent = [.. LeftTangent], RightTangent = [.. RightTangent] };
}

public sealed class Path2DData
{
    public const int MaxPoints = 100;
    public static readonly string[] Properties = ["Closed", "Color3", "Thickness", "Visible", "ZIndex"];
    public static readonly string[] Methods = ["GetControlPoint", "GetControlPoints", "GetMaxControlPoints", "GetPositionOnCurve", "GetLength", "GetBoundingRect", "GetPositionOnCurveArcLength", "GetTangentOnCurve", "GetTangentOnCurveArcLength", "InsertControlPoint", "RemoveControlPoint", "SetControlPoints", "UpdateControlPoint", "ControlPointChanged"];
    public bool Closed { get; set; }
    public float[] Color { get; set; } = [0, 0, 0];
    public float Thickness { get; set; } = 1;
    public bool Visible { get; set; } = true;
    public int ZIndex { get; set; } = 1;
    public List<Path2DPointData> Points { get; set; } = [];

    public float[] Sample(double t)
    {
        if (Points.Count < 2) throw new InvalidOperationException("Path requires at least two points.");
        var segments = Points.Count - 1 + (Closed && Points.Count >= 3 ? 1 : 0);
        var segment = Math.Min(segments - 1, (int)Math.Floor(t * segments));
        var u = t * segments - segment;
        var a = Points[segment];
        var b = Points[(segment + 1) % Points.Count];
        var v = 1 - u;
        var result = new float[4];
        for (var i = 0; i < 4; i++)
        {
            double p0 = a.Position[i], p1 = p0 + a.RightTangent[i], p3 = b.Position[i], p2 = p3 + b.LeftTangent[i];
            var coordinate = v * v * v * p0 + 3 * v * v * u * p1 + 3 * v * u * u * p2 + u * u * u * p3;
            result[i] = (float)Math.Clamp(coordinate, -float.MaxValue, float.MaxValue);
        }
        return result;
    }
}

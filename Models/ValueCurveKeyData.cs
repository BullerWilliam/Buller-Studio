namespace BullerStudio.Models;

public sealed record ValueCurveStoredValue(string Type, double Number = 0, bool Boolean = false, string Text = "", float X = 0, float Y = 0, float Z = 0);
public sealed record ValueCurveKeyData(float Time, ValueCurveStoredValue Value, CurveInterpolation Interpolation, double? LeftTangent = null, double? RightTangent = null);

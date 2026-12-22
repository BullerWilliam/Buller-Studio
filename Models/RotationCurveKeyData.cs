namespace BullerStudio.Models;

public readonly record struct RotationCurveKeyData(float Time, float X, float Y, float Z, float W,
    CurveInterpolation Interpolation, float? LeftTangent = null, float? RightTangent = null);

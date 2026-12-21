namespace BullerStudio.Models;

public enum CurveInterpolation { Constant, Linear, Cubic }

public readonly record struct FloatCurveKeyData(float Time, float Value, CurveInterpolation Interpolation,
    float? LeftTangent = null, float? RightTangent = null);

namespace BullerStudio.Services;

internal static class UDimArithmetic
{
    internal static bool TryAdd(float[] left, float[] right, bool subtract, out float[] value) =>
        TryCombine(left, right, (a, b) => subtract ? a - b : a + b, out value);

    internal static bool TryLerp(float[] left, float[] right, double alpha, out float[] value)
    {
        value = [];
        return left.Length == 4 && double.IsFinite(alpha) && alpha >= 0 && alpha <= 1
            && TryCombine(left, right, (a, b) => alpha == 0 ? a : alpha == 1 ? b : a + (b - a) * alpha, out value);
    }

    private static bool TryCombine(float[] left, float[] right, Func<double,double,double> combine, out float[] value)
    {
        value = [];
        if (left.Length is not (2 or 4) || left.Length != right.Length || !left.All(float.IsFinite) || !right.All(float.IsFinite)) return false;
        var result = left.Zip(right, (a,b) => (float)combine(a,b)).ToArray();
        if (!result.All(float.IsFinite)) return false;
        value = result;
        return true;
    }
}

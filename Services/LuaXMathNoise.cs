// Luau-compatible Perlin permutation and gradients, based on the MIT-licensed Luau VM math library; see third_party/luau-noise/NOTICE.
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private static readonly byte[] NoisePermutation =
    [
        151,160,137,91,90,15,131,13,201,95,96,53,194,233,7,225,140,36,103,30,69,142,8,99,37,240,21,10,23,
        190,6,148,247,120,234,75,0,26,197,62,94,252,219,203,117,35,11,32,57,177,33,88,237,149,56,87,174,20,
        125,136,171,168,68,175,74,165,71,134,139,48,27,166,77,146,158,231,83,111,229,122,60,211,133,230,220,105,92,
        41,55,46,245,40,244,102,143,54,65,25,63,161,1,216,80,73,209,76,132,187,208,89,18,169,200,196,135,130,
        116,188,159,86,164,100,109,198,173,186,3,64,52,217,226,250,124,123,5,202,38,147,118,126,255,82,85,212,207,
        206,59,227,47,16,58,17,182,189,28,42,223,183,170,213,119,248,152,2,44,154,163,70,221,153,101,155,167,43,
        172,9,129,22,39,253,19,98,108,110,79,113,224,232,178,185,112,104,218,246,97,228,251,34,242,193,238,210,144,
        12,191,179,162,241,81,51,145,235,249,14,239,107,49,192,214,31,181,199,106,157,184,84,204,176,115,121,50,45,
        127,4,150,254,138,236,205,93,222,114,67,29,24,72,243,141,128,195,78,66,215,61,156,180
    ];

    private static double LuauNoise(CallbackArguments args)
    {
        double ReadOptional(int index) => args.Count <= index || args[index].IsNil() ? 0 : RequireLuauNumber(args, index, "noise");
        double x = RequireLuauNumber(args, 0, "noise"), y = ReadOptional(1), z = ReadOptional(2);
        if (!double.IsFinite(x) || !double.IsFinite(y) || !double.IsFinite(z)) return double.NaN;

        static (int cell, float fraction) Split(double n)
        {
            float wrapped = (float)(n % 256);
            float floor = MathF.Floor(wrapped);
            return ((int)floor, wrapped - floor);
        }

        static int Hash(int x, int y, int z) => NoisePermutation[(NoisePermutation[(NoisePermutation[x & 255] + y) & 255] + z) & 255];
        static float Gradient(int hash, float x, float y, float z) => (hash & 15) switch
        {
            0 or 12 => x + y, 1 or 14 => -x + y, 2 => x - y, 3 => -x - y,
            4 => x + z, 5 => -x + z, 6 => x - z, 7 => -x - z,
            8 => y + z, 9 or 13 => -y + z, 10 => y - z, _ => -y - z
        };
        static float Smooth(float t) => t * t * t * (10 + t * (6 * t - 15));
        static float Blend(float a, float b, float t) => a + t * (b - a);

        var (ix, dx) = Split(x);
        var (iy, dy) = Split(y);
        var (iz, dz) = Split(z);
        float u = Smooth(dx), v = Smooth(dy), w = Smooth(dz);
        float Corner(int i, int j, int k) => Gradient(Hash(ix + i, iy + j, iz + k), dx - i, dy - j, dz - k);
        float Row(int j, int k) => Blend(Corner(0, j, k), Corner(1, j, k), u);
        float Plane(int k) => Blend(Row(0, k), Row(1, k), v);
        return Blend(Plane(0), Plane(1), w);
    }
}

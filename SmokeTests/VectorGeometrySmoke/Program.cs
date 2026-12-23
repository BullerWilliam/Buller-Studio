using BullerStudio.Services;

static void Near(double a, double b, double tolerance = 1e-6)
{
    if (!double.IsFinite(a) || Math.Abs(a - b) > tolerance) throw new Exception($"Expected {b}, got {a}");
}
foreach (var scale in new[] { 1f, 1e-30f, 1e30f })
{
    var a = new[] { 3 * scale, 4 * scale };
    Near(VectorGeometry.Magnitude(a) / scale, 5);
    var unit = VectorGeometry.Unit(a);
    Near(unit[0], .6);
    Near(unit[1], .8);
    Near(VectorGeometry.Angle2([scale, 0], [0, -scale], false), Math.PI / 2);
    Near(VectorGeometry.Angle2([scale, 0], [0, -scale], true), -Math.PI / 2);
    Near(VectorGeometry.Angle2([scale, 0], [-scale, 0], true), Math.PI);
    Near(VectorGeometry.Angle3([scale, 0, 0], [0, scale, 0], null), Math.PI / 2);
    Near(VectorGeometry.Angle3([scale, 0, 0], [0, scale, 0], [0, 0, -scale]), -Math.PI / 2);
    Near(VectorGeometry.Angle3([scale, 0, 0], [-scale, 0, 0], [0, 0, 1]), Math.PI);
}
if (!VectorGeometry.Unit([0, 0, 0]).SequenceEqual(new float[3])) throw new Exception("Zero vector policy");
Near(VectorGeometry.Angle2([0, 0], [-1, -1], true), 0);
Near(VectorGeometry.Angle3([0, 0, 0], [-1, -1, -1], null), 0);
var source = new float[] { 2, 4, 6 };
if (!VectorGeometry.Extremum(source, new float[][] { [1, 5, 3], [3, 0, 8] }, Math.Min).SequenceEqual(new float[] { 1, 0, 3 })
    || !VectorGeometry.Extremum(source, new float[][] { [1, 5, 3], [3, 0, 8] }, Math.Max).SequenceEqual(new float[] { 3, 5, 8 })
    || !VectorGeometry.Extremum(source, Array.Empty<float[]>(), Math.Max).SequenceEqual(source)
    || !source.SequenceEqual(new float[] { 2, 4, 6 })) throw new Exception("Extremum mismatch");
Console.WriteLine("Vector geometry passed.");

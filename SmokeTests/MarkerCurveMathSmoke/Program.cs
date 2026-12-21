using BullerStudio.Models;
using BullerStudio.Services;

var marks = MarkerCurveData.Normalize([new(2, "second"), new(0, "first"), new(2, "duplicate"), new(1, "\n")]);
Check(marks.SequenceEqual([new(0, "first"), new(2, "second")]), "ordered validated stable load");
Check(MarkerCurveData.Insert(marks, new(1, "middle")) == (true, 2), "ordered insertion");
Check(MarkerCurveData.Insert(marks, new(1, "updated")) == (false, 2) && marks[1].Value == "updated", "same time replacement");
Check(MarkerCurveData.Insert(marks, new(float.PositiveInfinity, "infinite")) == (false, 0), "finite timestamps");
Check(MarkerCurveData.IsValid(new(4, new string('a', 64))) && !MarkerCurveData.IsValid(new(4, new string('a', 65))), "text limit");
Check(MarkerCurveData.IsValid(new(4, string.Concat(Enumerable.Repeat("😀", 64))))
    && !MarkerCurveData.IsValid(new(4, "\0")) && !MarkerCurveData.IsValid(new(4, "\uD800")), "Unicode scalar validation");
Check(MarkerCurveData.Remove(marks, 2, 20) == 2 && marks.SequenceEqual([new(0, "first")]), "bounded range removal");
var full = MarkerCurveData.Normalize(Enumerable.Range(0, 4100).Select(i => new MarkerCurvePoint(i, "mark")));
Check(full.Count == 4096 && MarkerCurveData.Insert(full, new(5000, "extra")) == (false, 0)
    && MarkerCurveData.Insert(full, new(0, "replace")) == (false, 1), "limit preserves replacement");
Console.WriteLine("MarkerCurve portable data tests passed.");

static void Check(bool success, string scenario)
{
    if (!success) throw new Exception($"MarkerCurve failed: {scenario}.");
}

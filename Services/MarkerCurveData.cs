using System.Globalization;
using System.Text;
using BullerStudio.Models;

namespace BullerStudio.Services;

internal static class MarkerCurveData
{
    internal const int MaximumMarkers = 4096;

    internal static bool IsValid(MarkerCurvePoint marker)
    {
        if (!float.IsFinite(marker.Time) || marker.Value is not { Length: <= 128 } value) return false;
        int count = 0;
        var text = value.AsSpan();
        while (!text.IsEmpty)
        {
            if (Rune.DecodeFromUtf16(text, out var rune, out var consumed) != System.Buffers.OperationStatus.Done
                || ++count > 64 || Rune.GetUnicodeCategory(rune) is UnicodeCategory.Control or UnicodeCategory.Format
                    or UnicodeCategory.LineSeparator or UnicodeCategory.ParagraphSeparator or UnicodeCategory.OtherNotAssigned) return false;
            text = text[consumed..];
        }
        return true;
    }

    internal static List<MarkerCurvePoint> Normalize(IEnumerable<MarkerCurvePoint> rows) =>
        rows.Take(MaximumMarkers).Where(IsValid).OrderBy(entry => entry.Time).DistinctBy(entry => entry.Time).ToList();

    internal static (bool Added, int Index) Insert(List<MarkerCurvePoint> markers, MarkerCurvePoint marker)
    {
        if (!IsValid(marker)) return (false, 0);
        int start = 0, end = markers.Count;
        while (start < end)
        {
            var middle = start + (end - start) / 2;
            if (markers[middle].Time < marker.Time) start = middle + 1;
            else end = middle;
        }
        bool added = start == markers.Count || markers[start].Time != marker.Time;
        if (added && markers.Count == MaximumMarkers) return (false, 0);
        if (added) markers.Insert(start, marker);
        else markers[start] = marker;
        return (added, start + 1);
    }

    internal static int Remove(List<MarkerCurvePoint> markers, int index, int count)
    {
        if (index < 1 || index > markers.Count || count < 1) return 0;
        var removed = Math.Min(markers.Count - index + 1, count);
        markers.RemoveRange(index - 1, removed);
        return removed;
    }
}

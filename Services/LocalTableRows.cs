namespace BullerStudio.Services;

internal sealed record LocalTableRows(double[] Heights, double[] Offsets, double Extent)
{
    internal static LocalTableRows Create(IReadOnlyList<double> childHeights, int columns, double spacing)
    {
        if (columns <= 0) throw new ArgumentOutOfRangeException(nameof(columns));
        var rowCount = childHeights.Count == 0 ? 0 : (childHeights.Count - 1) / columns + 1;
        var heights = new double[rowCount];
        var offsets = new double[rowCount];
        for (var index = 0; index < childHeights.Count; index++)
        {
            var row = index / columns;
            heights[row] = Math.Max(heights[row], childHeights[index]);
        }
        var extent = 0d;
        for (var row = 0; row < rowCount; row++)
        {
            offsets[row] = extent;
            extent += heights[row];
            if (row + 1 < rowCount) extent += spacing;
        }
        return new(heights, offsets, extent);
    }
}

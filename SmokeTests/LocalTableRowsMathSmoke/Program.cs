using BullerStudio.Services;

static void Check(double[] children, int columns, double spacing, double[] heights, double[] offsets, double extent)
{
    var plan = LocalTableRows.Create(children, columns, spacing);
    if (!plan.Heights.SequenceEqual(heights) || !plan.Offsets.SequenceEqual(offsets) || plan.Extent != extent)
        throw new Exception($"Table rows: {string.Join(",", plan.Heights)} / {string.Join(",", plan.Offsets)} / {plan.Extent}");
}
Check([10,20,50],2,5,[20,50],[0,25],75);
Check([50,10,5,12,8],2,3,[50,12,8],[0,53,68],76);
Check([],2,5,[],[],0);
Check([10],4,5,[10],[0],10);
Check([5,12,4],1,2,[5,12,4],[0,7,21],25);
Console.WriteLine("LOCAL_TABLE_ROWS_MATH_OK");

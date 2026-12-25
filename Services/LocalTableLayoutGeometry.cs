namespace BullerStudio.Services;

public static class LocalTableLayoutGeometry
{
    public sealed record RowPlan(double[] Heights,double[] Offsets,double Extent);
    public static (double Horizontal,double Vertical) ResolvePadding(float[] scale,float[] offset,double width,double height)
    {
        var sx=scale.Length>0&&float.IsFinite(scale[0])?scale[0]:0;
        var sy=scale.Length>1&&float.IsFinite(scale[1])?scale[1]:0;
        var ox=offset.Length>0&&float.IsFinite(offset[0])?offset[0]:0;
        var oy=offset.Length>1&&float.IsFinite(offset[1])?offset[1]:0;
        return (Math.Max(0,sx*width+ox),Math.Max(0,sy*height+oy));
    }
    public static (int Column,int Row) Cell(int index,int count,int columns,string majorAxis)
    {
        columns=Math.Max(1,columns); count=Math.Max(0,count); if(count==0)return (0,0);
        var rows=(count+columns-1)/columns;
        return majorAxis=="ColumnMajor" ? (index/rows,index%rows) : (index%columns,index/columns);
    }
    public static RowPlan Rows(IReadOnlyList<double> childHeights,int columns,double spacing,string majorAxis)
    {
        columns=Math.Max(1,columns);
        var rowCount=childHeights.Count==0?0:(childHeights.Count-1)/columns+1;
        var heights=new double[rowCount];
        for(var i=0;i<childHeights.Count;i++){var cell=Cell(i,childHeights.Count,columns,majorAxis);if(cell.Row<rowCount)heights[cell.Row]=Math.Max(heights[cell.Row],childHeights[i]);}
        var offsets=new double[rowCount];var extent=0d;
        for(var row=0;row<rowCount;row++){offsets[row]=extent;extent+=heights[row];if(row+1<rowCount)extent+=Math.Max(0,spacing);}
        return new(heights,offsets,extent);
    }
}

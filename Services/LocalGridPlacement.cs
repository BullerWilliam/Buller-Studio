namespace BullerStudio.Services;

public static class LocalGridPlacement
{
    public static (int Columns,int Rows) Dimensions(int count,int capacity,string direction)
    {
        if(count<=0)return (0,0);
        capacity=Math.Clamp(capacity,1,count);
        var lines=1+(count-1)/capacity;
        return direction=="Vertical"?(lines,capacity):(capacity,lines);
    }

    public static (int Column,int Row) Cell(int index,int count,int capacity,string direction,string corner)
    {
        if(index<0||index>=count)throw new ArgumentOutOfRangeException(nameof(index));
        capacity=Math.Clamp(capacity,1,count);
        var (columns,rows)=Dimensions(count,capacity,direction);
        var column=direction=="Vertical"?index/capacity:index%capacity;
        var row=direction=="Vertical"?index%capacity:index/capacity;
        if(corner is "TopRight" or "BottomRight")column=columns-1-column;
        if(corner is "BottomLeft" or "BottomRight")row=rows-1-row;
        return (column,row);
    }
}

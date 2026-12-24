namespace BullerStudio.Services;

public static class LocalListWrapping
{
    public static (int Start,int Count)[] Split(IReadOnlyList<double> basis,double capacity,double spacing)
    {
        if(basis.Count==0)return [];
        var lines=new List<(int Start,int Count)>();
        var start=0;
        var occupied=0d;
        for(var index=0;index<basis.Count;index++)
        {
            var next=basis[index];
            if(index>start && occupied+spacing+next>capacity+.000001)
            {
                lines.Add((start,index-start));
                start=index;
                occupied=0;
            }
            if(index>start)occupied+=spacing;
            occupied+=next;
        }
        lines.Add((start,basis.Count-start));
        return lines.ToArray();
    }
}

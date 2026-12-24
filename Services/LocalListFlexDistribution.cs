namespace BullerStudio.Services;

public static class LocalListFlexDistribution
{
    public static bool IsValid(string? value)=>value is "None" or "Fill" or "SpaceAround" or "SpaceBetween" or "SpaceEvenly";

    public static (double Leading,double Spacing,double Content) Position(string mode,double capacity,double itemExtent,int count,double padding,string alignment)
    {
        if(count<=0)return (0,padding,0);
        var content=itemExtent+padding*Math.Max(0,count-1);
        var free=Math.Max(0,capacity-content);
        var extra=mode switch
        {
            "SpaceAround"=>free/count,
            "SpaceBetween" when count>1=>free/(count-1),
            "SpaceEvenly"=>free/(count+1),
            _=>0
        };
        var leading=mode switch
        {
            "SpaceAround"=>extra/2,
            "SpaceBetween" when count>1=>0,
            "SpaceEvenly"=>extra,
            _=>alignment=="Center"?free/2:alignment is "Right" or "Bottom" or "End"?free:0
        };
        return (leading,padding+extra,content+extra*Math.Max(0,count-1));
    }
}

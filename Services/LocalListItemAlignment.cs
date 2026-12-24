namespace BullerStudio.Services;

public static class LocalListItemAlignment
{
    public static bool IsValid(string? value)=>value is "Automatic" or "Start" or "Center" or "End" or "Stretch";

    public static string Resolve(string? layout,string? item,string fallback)
    {
        if(IsValid(item)&&item!="Automatic")return item!;
        if(IsValid(layout)&&layout!="Automatic")return layout!;
        return fallback;
    }
}

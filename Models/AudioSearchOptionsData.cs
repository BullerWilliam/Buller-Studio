namespace BullerStudio.Models;

public sealed class AudioSearchOptionsData
{
    public static readonly string[] TextProperties = ["Album", "Artist", "SearchKeyword", "Tag", "Title"];
    public static readonly string[] NumberProperties = ["MinDuration", "MaxDuration", "MaxPageSize"];
    public static readonly string[] AudioSubTypes = ["Music", "SoundEffect"];
    public static readonly string[] SortTypes = ["Relevance", "MostUsed", "Trending", "RecentlyCreated", "ShortestToLongest", "LongestToShortest"];

    public string Album { get; set; } = string.Empty;
    public string Artist { get; set; } = string.Empty;
    public string SearchKeyword { get; set; } = string.Empty;
    public string Tag { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string AudioSubType { get; set; } = "Music";
    public string SortType { get; set; } = "Relevance";
    public int MinDuration { get; set; }
    public int MaxDuration { get; set; }
    public int MaxPageSize { get; set; }

    public static string? CanonicalProperty(string name) =>
        TextProperties.Concat(NumberProperties).Concat(["AudioSubType", "SortType"])
        .FirstOrDefault(candidate => candidate.Equals(name, StringComparison.OrdinalIgnoreCase));

    public string? GetText(string name) => name switch
    {
        "Album" => Album, "Artist" => Artist, "SearchKeyword" => SearchKeyword, "Tag" => Tag, "Title" => Title,
        "AudioSubType" => AudioSubType, "SortType" => SortType, _ => null
    };

    public int? GetNumber(string name) => name switch
    {
        "MinDuration" => MinDuration, "MaxDuration" => MaxDuration, "MaxPageSize" => MaxPageSize, _ => null
    };

    public bool TrySetText(string name, string value)
    {
        switch (name)
        {
            case "Album": Album = value; return true;
            case "Artist": Artist = value; return true;
            case "SearchKeyword": SearchKeyword = value; return true;
            case "Tag": Tag = value; return true;
            case "Title": Title = value; return true;
            case "AudioSubType" when AudioSubTypes.Contains(value): AudioSubType = value; return true;
            case "SortType" when SortTypes.Contains(value): SortType = value; return true;
            default: return false;
        }
    }

    public bool TrySetNumber(string name, double value)
    {
        if (!double.IsFinite(value) || value < 0 || value > int.MaxValue || Math.Truncate(value) != value) return false;
        switch (name)
        {
            case "MinDuration": MinDuration = (int)value; return true;
            case "MaxDuration": MaxDuration = (int)value; return true;
            case "MaxPageSize": MaxPageSize = Math.Min(100, (int)value); return true;
            default: return false;
        }
    }
}

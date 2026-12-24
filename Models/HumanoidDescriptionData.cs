namespace BullerStudio.Models;

public sealed class HumanoidDescriptionData
{
    public static readonly string[] Assets = ["ClimbAnimation", "Face", "FallAnimation", "GraphicTShirt", "Head", "IdleAnimation", "JumpAnimation", "LeftArm", "LeftLeg", "MoodAnimation", "Pants", "RightArm", "RightLeg", "RunAnimation", "Shirt", "SwimAnimation", "Torso", "WalkAnimation"];
    public static readonly string[] Scales = ["BodyTypeScale", "DepthScale", "HeadScale", "HeightScale", "ProportionScale", "WidthScale"];
    public static readonly string[] Accessories = ["BackAccessory", "FaceAccessory", "FrontAccessory", "HairAccessory", "HatAccessory", "NeckAccessory", "ShouldersAccessory", "WaistAccessory"];
    public static readonly string[] Colors = ["HeadColor", "LeftArmColor", "LeftLegColor", "RightArmColor", "RightLegColor", "TorsoColor"];
    public static readonly string[] Booleans = ["StaticFacialAnimation", "UseAvatarSettings"];
    public static readonly string[] Properties = [.. Assets, .. Scales, .. Accessories, .. Colors, .. Booleans];
    public Dictionary<string, long> AssetValues { get; set; } = new();
    public Dictionary<string, float> ScaleValues { get; set; } = new();
    public Dictionary<string, string> AccessoryValues { get; set; } = new();
    public Dictionary<string, float[]> ColorValues { get; set; } = new();
    public Dictionary<string, bool> BooleanValues { get; set; } = new();
    public Dictionary<string,List<long>> Emotes {get;set;}=new(StringComparer.Ordinal);
    public List<HumanoidEquippedEmoteData> EquippedEmotes {get;set;}=[];
    public static readonly string[] EmoteMembers=["AddEmote","RemoveEmote","SetEmotes","GetEmotes","SetEquippedEmotes","GetEquippedEmotes","EmotesChanged","EquippedEmotesChanged"];
    public const int MaxEmoteNames=128,MaxEmoteIdsPerName=32,MaxEmoteIds=1024,MaxEquippedEmotes=8;
    public static bool ValidEmoteName(string? name)=>!string.IsNullOrWhiteSpace(name)&&name.Length<=128&&!name.Any(char.IsControl);
    public static bool ValidEmoteId(long id)=>id>0&&id<=9007199254740991L;
    public void NormalizeEmotes()
    {
        var next=new Dictionary<string,List<long>>(StringComparer.Ordinal);int total=0;
        if(Emotes is not null)
        foreach(var (name,ids) in Emotes)
        {
            if(next.Count>=MaxEmoteNames||total>=MaxEmoteIds)break;
            if(!ValidEmoteName(name)||ids is null)continue;
            var valid=ids.Where(ValidEmoteId).Distinct().Take(Math.Min(MaxEmoteIdsPerName,MaxEmoteIds-total)).ToList();
            if(valid.Count==0)continue;
            next[name]=valid;total+=valid.Count;
        }
        Emotes=next;
        var seen=new HashSet<int>();
        EquippedEmotes=(EquippedEmotes??[]).Where(slot=>slot is not null&&slot.Slot>=1&&slot.Slot<=MaxEquippedEmotes&&
            ValidEmoteName(slot.Name)&&Emotes.TryGetValue(slot.Name,out var ids)&&(!slot.Id.HasValue||ids.Contains(slot.Id.Value))&&seen.Add(slot.Slot)).Take(MaxEquippedEmotes).ToList();
    }

    public double GetNumber(string name) => Assets.Contains(name) ? (double)AssetValues.GetValueOrDefault(name) : ScaleValues.GetValueOrDefault(name, name is "BodyTypeScale" or "ProportionScale" ? 0f : 1f);
    public bool TrySetNumber(string name, double value)
    {
        if (!double.IsFinite(value) || value < 0) return false;
        if (Assets.Contains(name) && value <= 9007199254740991d && Math.Truncate(value) == value)
        { AssetValues[name] = (long)value; return true; }
        if (Scales.Contains(name) && value <= float.MaxValue)
        { ScaleValues[name] = (float)value; return true; }
        return false;
    }
    public string GetAccessory(string name) => AccessoryValues.GetValueOrDefault(name, string.Empty);
    public float[] GetColor(string name) => ColorValues.TryGetValue(name, out var value) && value is { Length: 3 } ? value : [1, 1, 1];
    public bool GetBoolean(string name) => BooleanValues.GetValueOrDefault(name);
}

public sealed record HumanoidEquippedEmoteData(int Slot,string Name,long? Id=null);

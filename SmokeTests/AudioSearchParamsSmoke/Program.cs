using System.Text.Json;
using BullerStudio.Models;
using BullerStudio.Services;

var scene = new GameProject();
Run(scene, """
    local options=Instance.new("AudioSearchParams", game.ReplicatedStorage)
    assert(options and options.Parent==game.ReplicatedStorage, "create and parent audio search options")
    assert(options:IsA("AudioSearchParams") and options:IsA("Instance"))
    assert(options.AudioSubType==Enum.AudioSubType.Music and options.SortType==Enum.AudioSortType.Relevance and options.MaxPageSize==0)
    local changed, property=0,0
    options.Changed:Connect(function(name) if name=="Title" then changed=changed+1 end end)
    options:GetPropertyChangedSignal("Title"):Connect(function() property=property+1 end)
    options.Title="Test track"
    options.Title="Test track"
    options.Artist="Local artist"
    options.Album="Local album"
    options.Tag="electronic"
    options.SearchKeyword="upbeat"
    options.AudioSubtype=Enum.AudioSubType.SoundEffect
    options.SortType=Enum.AudioSortType.ShortestToLongest
    options.MinDuration=5
    options.MaxDuration=90
    options.MaxPageSize=150
    assert(options:GetProperty("Title")=="Test track" and changed==1 and property==1)
    assert(options.AudioSubType==Enum.AudioSubType.SoundEffect and options.AudioSubtype==options.AudioSubType)
    assert(options.MinDuration==5 and options.MaxDuration==90 and options.MaxPageSize==100)
    assert(not pcall(function() options.Title=5 end))
    assert(not pcall(function() options.MinDuration=1.5 end))
    assert(not pcall(function() options.MaxDuration=-1 end))
    assert(not pcall(function() options.SortType="Invalid" end))
    assert(options.Title=="Test track" and options.MinDuration==5 and options.MaxDuration==90)
    local cloned=options:Clone()
    assert(cloned.Title==options.Title and cloned.AudioSubtype==options.AudioSubtype)
    cloned.Name="AudioClone"; cloned.Parent=game.ReplicatedStorage
    cloned.Title="Clone track"
    assert(options.Title=="Test track")
    print("AUDIO_SEARCH_PARAMS_OK")
    """, "AUDIO_SEARCH_PARAMS_OK");
var restored = JsonSerializer.Deserialize<GameProject>(JsonSerializer.Serialize(scene, GameProjectStore.JsonOptions), GameProjectStore.JsonOptions)!;
GameProjectStore.EnsureProject(restored);
Run(restored, """
    local options=game.ReplicatedStorage.AudioSearchParams
    local cloned=game.ReplicatedStorage.AudioClone
    assert(options.Title=="Test track" and cloned.Title=="Clone track")
    assert(options.Artist=="Local artist" and options.Album=="Local album" and options.Tag=="electronic" and options.SearchKeyword=="upbeat")
    assert(options.MinDuration==5 and options.MaxDuration==90 and options.MaxPageSize==100)
    assert(options.SortType==Enum.AudioSortType.ShortestToLongest and options.AudioSubType==Enum.AudioSubType.SoundEffect)
    print("AUDIO_SEARCH_PARAMS_RELOAD_OK")
    """, "AUDIO_SEARCH_PARAMS_RELOAD_OK");

static void Run(GameProject scene, string source, string sentinel)
{
    scene.Scripts.Clear();
    var script = new GameScript { Source = source };
    scene.Scripts.Add(script);
    var logs = new List<string>();
    new LuaXRuntime(scene, output: logs.Add).Run(script.Id);
    if (!logs.SequenceEqual([sentinel, $"{script.Name} finished."]))
        throw new Exception(string.Join(Environment.NewLine, logs));
    Console.WriteLine(sentinel);
}

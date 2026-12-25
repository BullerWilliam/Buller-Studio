using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private static string? LocalAudioPlayerProperty(SceneNode node, string name) =>
        node.Type == "AudioPlayer" && new[] { "Asset", "AutoLoad", "AutoPlay", "LoopRegion", "Looping", "PlaybackRegion", "PlaybackSpeed", "TimePosition", "Volume" }.FirstOrDefault(candidate => candidate.Equals(name, StringComparison.OrdinalIgnoreCase)) is { } property ? property : null;

    private DynValue GetLocalAudioPlayerProperty(SceneNode node, string name)
    {
        var data = node.LocalAudioPlayer ?? new LocalAudioPlayerData();
        return name.ToLowerInvariant() switch
        {
            "asset" => DynValue.NewString(data.Asset),
            "autoload" => DynValue.NewBoolean(data.AutoLoad),
            "autoplay" => DynValue.NewBoolean(data.AutoPlay),
            "looping" => DynValue.NewBoolean(data.Looping),
            "playbackspeed" => DynValue.NewNumber(data.PlaybackSpeed),
            "timeposition" => DynValue.NewNumber(data.TimePosition),
            "volume" => DynValue.NewNumber(data.Volume),
            "playbackregion" => NumberRangeValue([data.PlaybackRegionMin, data.PlaybackRegionMax]),
            "loopregion" => NumberRangeValue([data.LoopRegionMin, data.LoopRegionMax]),
            _ => DynValue.Nil
        };
    }

    private DynValue SetLocalAudioPlayerProperty(SceneNode node, string name, DynValue value)
    {
        if (!instances.TryGetValue(node.Id, out var liveInstance) || !IsLiveInstance(node, liveInstance)) return DynValue.Nil;
        var data = node.LocalAudioPlayer ?? new LocalAudioPlayerData();
        var old = new LocalAudioPlayerData { Asset=data.Asset, AutoLoad=data.AutoLoad, AutoPlay=data.AutoPlay, Looping=data.Looping, Volume=data.Volume, PlaybackSpeed=data.PlaybackSpeed, TimePosition=data.TimePosition, PlaybackRegionMin=data.PlaybackRegionMin, PlaybackRegionMax=data.PlaybackRegionMax, LoopRegionMin=data.LoopRegionMin, LoopRegionMax=data.LoopRegionMax };
        var key = name.ToLowerInvariant();
        switch (key)
        {
            case "asset" when value.Type == DataType.String: data.Asset = value.String; break;
            case "autoload" when value.Type == DataType.Boolean: data.AutoLoad = value.Boolean; break;
            case "autoplay" when value.Type == DataType.Boolean: data.AutoPlay = value.Boolean; break;
            case "looping" when value.Type == DataType.Boolean: data.Looping = value.Boolean; break;
            case "playbackspeed" when value.Type == DataType.Number && double.IsFinite(value.Number) && value.Number >= 0: data.PlaybackSpeed = (float)Math.Clamp(value.Number, 0, 20); break;
            case "volume" when value.Type == DataType.Number && double.IsFinite(value.Number) && value.Number >= 0: data.Volume = (float)Math.Clamp(value.Number, 0, 3); break;
            case "timeposition" when value.Type == DataType.Number && double.IsFinite(value.Number) && value.Number >= 0 && float.IsFinite((float)value.Number): data.TimePosition = (float)value.Number; break;
            case "playbackregion" when TryReadNumberRange(value, out var playback): data.PlaybackRegionMin = playback[0]; data.PlaybackRegionMax = playback[1]; break;
            case "loopregion" when TryReadNumberRange(value, out var loop): data.LoopRegionMin = loop[0]; data.LoopRegionMax = loop[1]; break;
            default: throw new ScriptRuntimeException($"Invalid AudioPlayer.{name} value.");
        }
        data.Normalize(); node.LocalAudioPlayer = data;
        var changed = key switch
        {
            "asset" => old.Asset != data.Asset, "autoload" => old.AutoLoad != data.AutoLoad, "autoplay" => old.AutoPlay != data.AutoPlay,
            "looping" => old.Looping != data.Looping, "playbackspeed" => old.PlaybackSpeed != data.PlaybackSpeed,
            "volume" => old.Volume != data.Volume, "timeposition" => old.TimePosition != data.TimePosition,
            "playbackregion" => old.PlaybackRegionMin != data.PlaybackRegionMin || old.PlaybackRegionMax != data.PlaybackRegionMax,
            "loopregion" => old.LoopRegionMin != data.LoopRegionMin || old.LoopRegionMax != data.LoopRegionMax, _ => false
        };
        var canonical = LocalAudioPlayerProperty(node, name)!; var current = GetLocalAudioPlayerProperty(node, canonical);
        if (instances.TryGetValue(node.Id, out var playerInstance)) playerInstance.Set(canonical, DynValue.Nil);
        if (changed) NotifyPropertyChanged(node, canonical, current);
        return DynValue.Nil;
    }

    private void InstallLocalAudioPlayer(SceneNode node, Table instance)
    {
        instance.Set("Asset", DynValue.NewString((node.LocalAudioPlayer ?? new LocalAudioPlayerData()).Asset));
        instance.Set("AutoLoad", DynValue.NewBoolean((node.LocalAudioPlayer ?? new LocalAudioPlayerData()).AutoLoad));
        instance.Set("AutoPlay", DynValue.NewBoolean((node.LocalAudioPlayer ?? new LocalAudioPlayerData()).AutoPlay));
        instance.Set("Looping", DynValue.NewBoolean((node.LocalAudioPlayer ?? new LocalAudioPlayerData()).Looping));
        instance.Set("PlaybackSpeed", DynValue.NewNumber((node.LocalAudioPlayer ?? new LocalAudioPlayerData()).PlaybackSpeed));
        instance.Set("TimePosition", DynValue.NewNumber((node.LocalAudioPlayer ?? new LocalAudioPlayerData()).TimePosition));
        instance.Set("Volume", DynValue.NewNumber((node.LocalAudioPlayer ?? new LocalAudioPlayerData()).Volume));
        instance.Set("PlaybackRegion", GetLocalAudioPlayerProperty(node, "PlaybackRegion"));
        instance.Set("LoopRegion", GetLocalAudioPlayerProperty(node, "LoopRegion"));
        foreach (var property in new[] { "Asset", "AutoLoad", "AutoPlay", "Looping", "PlaybackSpeed", "TimePosition", "Volume", "PlaybackRegion", "LoopRegion" })
            instance.Set(property, DynValue.Nil);
    }
}

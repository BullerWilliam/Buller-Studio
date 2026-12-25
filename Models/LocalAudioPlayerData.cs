namespace BullerStudio.Models;

/// <summary>Locally persisted AudioPlayer authoring metadata; it does not represent playback.</summary>
public sealed class LocalAudioPlayerData
{
    public string Asset { get; set; } = string.Empty;
    public bool AutoLoad { get; set; }
    public bool AutoPlay { get; set; }
    public bool Looping { get; set; }
    public float Volume { get; set; } = 1;
    public float PlaybackSpeed { get; set; } = 1;
    public float TimePosition { get; set; }
    public float PlaybackRegionMin { get; set; }
    public float PlaybackRegionMax { get; set; }
    public float LoopRegionMin { get; set; }
    public float LoopRegionMax { get; set; }
    public void Normalize()
    {
        Asset ??= string.Empty;
        Volume = float.IsFinite(Volume) ? Math.Clamp(Volume, 0, 3) : 1;
        PlaybackSpeed = float.IsFinite(PlaybackSpeed) ? Math.Clamp(PlaybackSpeed, 0, 20) : 1;
        TimePosition = float.IsFinite(TimePosition) ? Math.Max(0, TimePosition) : 0;
        PlaybackRegionMin = float.IsFinite(PlaybackRegionMin) ? Math.Max(0, PlaybackRegionMin) : 0;
        PlaybackRegionMax = float.IsFinite(PlaybackRegionMax) ? Math.Max(0, PlaybackRegionMax) : 0;
        LoopRegionMin = float.IsFinite(LoopRegionMin) ? Math.Max(0, LoopRegionMin) : 0;
        LoopRegionMax = float.IsFinite(LoopRegionMax) ? Math.Max(0, LoopRegionMax) : 0;
        if (PlaybackRegionMax > 0 && PlaybackRegionMax < PlaybackRegionMin) (PlaybackRegionMin, PlaybackRegionMax) = (PlaybackRegionMax, PlaybackRegionMin);
        if (LoopRegionMax > 0 && LoopRegionMax < LoopRegionMin) (LoopRegionMin, LoopRegionMax) = (LoopRegionMax, LoopRegionMin);
    }
}

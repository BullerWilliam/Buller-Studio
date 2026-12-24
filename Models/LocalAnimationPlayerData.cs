namespace BullerStudio.Models;

public sealed class LocalAnimationPlayerData
{
    public static readonly string[] Properties=["AnimationContent","AutoPlay","Enabled","IsPlaying","Loop","Speed","TimePosition"];
    public static readonly string[] Methods=["Play","Pause","Stop","GetParameter","SetParameter"];
    public static readonly string[] Events=["Ended","Stopped"];
    public string Uri {get;set;}=string.Empty;
    public bool AutoPlay {get;set;}=true;
    public bool Loop {get;set;}=true;
    public float Speed {get;set;}=1;
    public static string? Property(SceneNode node,string name)=>node.Type=="AnimationPlayer"
        ?Properties.FirstOrDefault(p=>p.Equals(name,StringComparison.OrdinalIgnoreCase)):null;
}
public sealed record LocalGifFrame(double Start,double Duration,byte[] Bgra);
public sealed record LocalGifClip(int Width,int Height,LocalGifFrame[] Frames,double Duration)
{
    public long ByteSize=>(long)Width*Height*4*Frames.Length;
    public int FrameIndex(double time)
    {
        if(Frames.Length==0)return 0;
        var index=Array.FindLastIndex(Frames,frame=>frame.Start<=time+1e-8);
        return Math.Clamp(index,0,Frames.Length-1);
    }
}
public sealed class LocalAnimationPlayback
{
    public LocalGifClip? Clip {get;set;}
    public LocalGifClip? SourceClip {get;set;}
    public ProjectAsset? SourceAsset {get;set;}
    public string ClipName {get;set;}="Default";
    public bool ClientClipScope {get;set;}
    public string Uri {get;set;}=string.Empty;
    public double Time {get;set;}
    public bool Playing {get;set;}
    public bool Started {get;set;}
    public bool Restart {get;set;}=true;
    public int FrameIndex=>Clip?.FrameIndex(Time)??0;
}

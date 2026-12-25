namespace BullerStudio.Services;

public sealed class LocalPageTransitionClock
{
    public int FromIndex { get; private set; }
    public int ToIndex { get; private set; }
    public double Duration { get; private set; }
    public double Elapsed { get; private set; }
    public bool Active { get; private set; }
    public double Progress => Duration <= 0 ? 1 : Math.Clamp(Elapsed / Duration, 0, 1);

    public bool Begin(int fromIndex, int toIndex, double duration, bool animated)
    {
        Cancel();
        if (!animated || fromIndex == toIndex || !double.IsFinite(duration) || duration <= 0) return false;
        FromIndex = fromIndex;
        ToIndex = toIndex;
        Duration = duration;
        Active = true;
        return true;
    }

    public bool Advance(double deltaSeconds)
    {
        if (!Active || !double.IsFinite(deltaSeconds) || deltaSeconds < 0) return false;
        Elapsed = Math.Min(Duration, Elapsed + deltaSeconds);
        if (Elapsed < Duration) return false;
        Active = false;
        return true;
    }

    public void Cancel()
    {
        Active = false;
        FromIndex = 0;
        ToIndex = 0;
        Duration = 0;
        Elapsed = 0;
    }
}

namespace BullerStudio.Services;

public sealed class LocalGamepadHaptics(Func<uint, ushort, ushort, bool> write)
{
    private bool largeSupported;
    private bool smallSupported;
    private double? large;
    private double? small;

    public uint? DeviceIndex { get; private set; }

    public bool SupportsMotor(string motor) =>
        DeviceIndex.HasValue && (motor == "Large" && largeSupported || motor == "Small" && smallSupported);

    public double? GetMotor(string motor) => !SupportsMotor(motor) ? null : motor == "Large" ? large : small;

    public void SelectDevice(uint? index, bool supportsLarge, bool supportsSmall)
    {
        if (index > 3) throw new ArgumentOutOfRangeException(nameof(index));
        if (DeviceIndex == index && largeSupported == supportsLarge && smallSupported == supportsSmall) return;
        Stop();
        DeviceIndex = index;
        largeSupported = index.HasValue && supportsLarge;
        smallSupported = index.HasValue && supportsSmall;
    }

    public bool TrySetMotor(string motor, double intensity)
    {
        if (!SupportsMotor(motor) || !double.IsFinite(intensity) || DeviceIndex is not { } index) return false;
        intensity = Math.Clamp(intensity, 0, 1);
        var nextLarge = motor == "Large" ? intensity : large;
        var nextSmall = motor == "Small" ? intensity : small;
        if (!write(index, MotorWord(nextLarge), MotorWord(nextSmall))) return false;
        large = nextLarge;
        small = nextSmall;
        return true;
    }

    public void Stop()
    {
        if (DeviceIndex is { } index && (large.GetValueOrDefault() > 0 || small.GetValueOrDefault() > 0))
            write(index, 0, 0);
        large = small = null;
    }

    private static ushort MotorWord(double? value) =>
        (ushort)Math.Round(value.GetValueOrDefault() * ushort.MaxValue, MidpointRounding.AwayFromZero);
}

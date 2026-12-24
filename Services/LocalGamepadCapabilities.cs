namespace BullerStudio.Services;

public static class LocalGamepadCapabilities
{
    internal static readonly (ushort Mask,string Name)[] ButtonMap =
    [
        (0x0001,"DPadUp"), (0x0002,"DPadDown"), (0x0004,"DPadLeft"), (0x0008,"DPadRight"),
        (0x0010,"ButtonStart"), (0x0020,"ButtonSelect"), (0x0040,"ButtonL3"), (0x0080,"ButtonR3"),
        (0x0100,"ButtonL1"), (0x0200,"ButtonR1"), (0x1000,"ButtonA"), (0x2000,"ButtonB"),
        (0x4000,"ButtonX"), (0x8000,"ButtonY")
    ];

    public static IReadOnlyCollection<string> Decode(ushort buttons, byte leftTrigger, byte rightTrigger,
        short leftX, short leftY, short rightX, short rightY)
    {
        var keys = new List<string>();
        foreach (var (mask,name) in ButtonMap)
            if ((buttons & mask) != 0) keys.Add(name);
        if (leftTrigger != 0) keys.Add("ButtonL2");
        if (rightTrigger != 0) keys.Add("ButtonR2");
        if (leftX != 0 || leftY != 0) keys.Add("Thumbstick1");
        if (rightX != 0 || rightY != 0) keys.Add("Thumbstick2");
        return keys.AsReadOnly();
    }
}

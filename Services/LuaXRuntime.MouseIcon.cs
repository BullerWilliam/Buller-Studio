using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private bool localMouseIconEnabled=true;
    private Action<bool>? localMouseIconHost;

    public void SetLocalMouseIconHost(Action<bool>? host)
    {
        if(ReferenceEquals(localMouseIconHost,host)) return;
        localMouseIconHost?.Invoke(true);
        localMouseIconHost=host;
        localMouseIconHost?.Invoke(localMouseIconEnabled);
    }

    private DynValue SetLocalMouseIconEnabled(DynValue value)
    {
        if(value.Type!=DataType.Boolean) throw new ScriptRuntimeException("MouseIconEnabled requires a boolean.");
        var enabled=value.Boolean;
        if(localMouseIconEnabled==enabled) return DynValue.Nil;
        localMouseIconHost?.Invoke(enabled);
        localMouseIconEnabled=enabled;
        NotifyLocalInputCapabilityProperty("MouseIconEnabled");
        return DynValue.Nil;
    }

    private void ResetLocalMouseIcon()
    {
        if(localMouseIconEnabled) return;
        localMouseIconHost?.Invoke(true);
        localMouseIconEnabled=true;
    }
}

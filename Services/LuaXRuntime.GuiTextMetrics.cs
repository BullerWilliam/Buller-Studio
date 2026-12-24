using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private Func<SceneNode,(double Width,double Height,bool Fits)>? localGuiTextMetricsProvider;

    public void SetLocalGuiTextMetricsProvider(Func<SceneNode,(double Width,double Height,bool Fits)>? provider)=>localGuiTextMetricsProvider=provider;

    private static bool IsLocalGuiTextMetricsMember(SceneNode node,string name)=>
        (node.Type is "TextLabel" or "TextButton" or "TextBox")
        && (name.Equals("TextBounds",StringComparison.OrdinalIgnoreCase) || name.Equals("TextFits",StringComparison.OrdinalIgnoreCase));

    private DynValue GetLocalGuiTextMetrics(SceneNode node,string name)
    {
        var wantFits=name.Equals("TextFits",StringComparison.OrdinalIgnoreCase);
        var unavailable=wantFits?DynValue.False:Vector2Value([0,0]);
        if(!instances.ContainsKey(node.Id) || localGuiTextMetricsProvider is null) return unavailable;
        SynchronizeInstances();
        if(!IsRenderedLocalGui(node)) return unavailable;
        var metrics=localGuiTextMetricsProvider(node);
        if(!double.IsFinite(metrics.Width) || !double.IsFinite(metrics.Height) || metrics.Width<0 || metrics.Height<0
            || metrics.Width>float.MaxValue || metrics.Height>float.MaxValue) return unavailable;
        return wantFits?DynValue.NewBoolean(metrics.Fits):Vector2Value([(float)metrics.Width,(float)metrics.Height]);
    }
}

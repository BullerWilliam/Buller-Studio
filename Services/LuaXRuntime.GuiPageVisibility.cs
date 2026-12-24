using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private Func<SceneNode,SceneNode,SceneNode?>? localPageVisibilityProvider;
    private readonly Dictionary<string,string?> localPageVisibilitySamples=new(StringComparer.Ordinal);

    public void SetLocalPageVisibilityProvider(Func<SceneNode,SceneNode,SceneNode?>? provider)
    {
        localPageVisibilityProvider=provider;
        localPageVisibilitySamples.Clear();
    }

    private bool HasLocalPageVisibilityListeners(SceneNode layout)=>
        (bindableEventCallbacks.TryGetValue(RemoteSignalKey(layout.Id,"PageEnter"),out var enter)&&enter.Any(listener=>listener.Connected))
        || (bindableEventCallbacks.TryGetValue(RemoteSignalKey(layout.Id,"PageLeave"),out var leave)&&leave.Any(listener=>listener.Connected));

    private void PollLocalPageVisibility()
    {
        if(localPageVisibilityProvider is null)return;
        var layouts=KnownNodes().Where(node=>node.Type=="UIPageLayout"&&instances.ContainsKey(node.Id)&&HasLocalPageVisibilityListeners(node)).ToArray();
        var owners=layouts.Select(node=>node.Id).ToHashSet(StringComparer.Ordinal);
        foreach(var stale in localPageVisibilitySamples.Keys.Where(id=>!owners.Contains(id)).ToArray())localPageVisibilitySamples.Remove(stale);
        foreach(var layout in layouts)
        {
            string? next=null;
            if(FindParentNode(layout) is { } parent && IsRenderedLocalGui(parent)
                && localPageVisibilityProvider(layout,parent) is { } page && instances.ContainsKey(page.Id)
                && GetPageNodes(layout).Any(candidate=>ReferenceEquals(candidate,page)))next=page.Id;
            var known=localPageVisibilitySamples.TryGetValue(layout.Id,out var previous);
            localPageVisibilitySamples[layout.Id]=next;
            if(!known||previous==next)continue;
            if(previous is not null)QueueLocalPageVisibilitySignal(layout,"PageLeave",previous);
            if(next is not null)QueueLocalPageVisibilitySignal(layout,"PageEnter",next);
        }
    }

    private void QueueLocalPageVisibilitySignal(SceneNode layout,string name,string pageId)
    {
        if(!instances.ContainsKey(layout.Id)||!instances.TryGetValue(pageId,out var page))return;
        if(!bindableEventCallbacks.TryGetValue(RemoteSignalKey(layout.Id,name),out var listeners))return;
        var argument=DynValue.NewTable(page);
        foreach(var listener in listeners.ToArray())
        {
            if(!listener.Connected||!IsTaskOwnerActive(listener.Owner))continue;
            scheduledTasks.Add(new ScheduledTask(listener.Owner,script.CreateCoroutine(listener.Function),[argument],0,true));
        }
    }
}

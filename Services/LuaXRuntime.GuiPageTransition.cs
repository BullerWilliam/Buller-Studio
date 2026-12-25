using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private readonly Dictionary<string,LocalPageTransitionClock> localPageTransitions=new(StringComparer.Ordinal);

    private static bool IsLocalPageTransitionMember(SceneNode n,string name) => n.Type=="UIPageLayout" && name is "Animated" or "TweenTime" or "EasingStyle" or "EasingDirection";

    private static DynValue GetLocalPageTransitionProperty(SceneNode n,string name) => name switch { "Animated" => DynValue.NewBoolean(n.Animated), "TweenTime" => DynValue.NewNumber(n.TweenTime), "EasingStyle" => DynValue.NewString(n.EasingStyle), _ => DynValue.NewString(n.EasingDirection) };

    private DynValue SetLocalPageTransitionProperty(SceneNode n,string name,DynValue value)
    {
        if(!instances.TryGetValue(n.Id,out var instance)||!IsLiveInstance(n,instance)) throw new ScriptRuntimeException("UIPageLayout is not live.");
        if(name=="Animated")
        {
            if(value.Type!=DataType.Boolean) throw new ScriptRuntimeException("Animated requires boolean.");
            if(n.Animated==value.Boolean)return DynValue.Nil;
            n.Animated=value.Boolean;
            if(!n.Animated)CancelLocalPageTransition(n);
        }
        else if(name is "EasingStyle" or "EasingDirection")
        {
            if(value.Type!=DataType.String || !IsPageEasing(value.String,name)) throw new ScriptRuntimeException($"{name} requires a supported easing value.");
            if(name=="EasingStyle") { if(n.EasingStyle==value.String)return DynValue.Nil; n.EasingStyle=value.String; }
            else { if(n.EasingDirection==value.String)return DynValue.Nil; n.EasingDirection=value.String; }
        }
        else
        {
            if(value.Type!=DataType.Number||!double.IsFinite(value.Number)||value.Number<0||value.Number>1000)throw new ScriptRuntimeException("TweenTime requires finite seconds from 0 to 1000.");
            var time=(float)value.Number; if(n.TweenTime==time)return DynValue.Nil; n.TweenTime=time;
            if(time==0)CancelLocalPageTransition(n);
        }
        NotifyPropertyChanged(n,name,GetLocalPageTransitionProperty(n,name));
        return DynValue.Nil;
    }

    private static bool IsPageEasing(string value,string name) => name=="EasingStyle"
        ? LocalPageTransitionGeometry.ValidStyle(value)
        : LocalPageTransitionGeometry.ValidDirection(value);

    private void BeginLocalPageTransition(SceneNode layout,int fromIndex,int toIndex,SceneNode[] pages)
    {
        CancelLocalPageTransition(layout);
        if(!layout.Animated || layout.TweenTime<=0 || !IsAttached(layout)) return;
        var clock=new LocalPageTransitionClock();
        if(!clock.Begin(fromIndex,toIndex,layout.TweenTime,true)) return;
        localPageTransitions[layout.Id]=clock;
        layout.LocalPageTransitionActive=false;
        layout.LocalPageTransitionProgress=0;
        layout.LocalPageTransitionFromId=null;
        layout.LocalPageTransitionToId=null;
        layout.LocalPageTransitionFromIndex=fromIndex;
        layout.LocalPageTransitionToIndex=toIndex;
        layout.LocalPageTransitionFromId=fromIndex>=1&&fromIndex<=pages.Length?pages[fromIndex-1].Id:null;
        layout.LocalPageTransitionToId=toIndex>=1&&toIndex<=pages.Length?pages[toIndex-1].Id:null;
        if(layout.LocalPageTransitionFromId is null||layout.LocalPageTransitionToId is null){CancelLocalPageTransition(layout);return;}
        var delta=toIndex-fromIndex;
        if(layout.Circular&&pages.Length>1)
        {
            if(delta>pages.Length/2)delta-=pages.Length;
            else if(delta<-(pages.Length/2))delta+=pages.Length;
        }
        layout.LocalPageTransitionDirection=Math.Sign(delta);
        layout.LocalPageTransitionActive=true;
        propertyChanged?.Invoke(layout,"PageTransitionProgress",DynValue.NewNumber(0));
    }

    private void AdvanceLocalPageTransitions(double elapsed)
    {
        foreach(var pair in localPageTransitions.ToArray())
        {
            var layout=FindNode(pair.Key);
            if(layout is not { Type:"UIPageLayout" } || !layout.LocalPageTransitionActive || !instances.ContainsKey(layout.Id))
            {
                localPageTransitions.Remove(pair.Key);
                continue;
            }
            var pages=GetPageNodes(layout);
            if(!IsAttached(layout)||!layout.Animated||layout.TweenTime<=0||GetCurrentPage(layout)?.Id!=layout.LocalPageTransitionToId
                ||layout.LocalPageTransitionFromId is null||layout.LocalPageTransitionToId is null
                ||pages.All(page=>page.Id!=layout.LocalPageTransitionFromId)
                ||pages.All(page=>page.Id!=layout.LocalPageTransitionToId))
            {
                CancelLocalPageTransition(layout);
                continue;
            }
            var fromIndex=Array.FindIndex(pages,page=>page.Id==layout.LocalPageTransitionFromId)+1;
            var toIndex=Array.FindIndex(pages,page=>page.Id==layout.LocalPageTransitionToId)+1;
            if(fromIndex!=layout.LocalPageTransitionFromIndex||toIndex!=layout.LocalPageTransitionToIndex)
            {
                CancelLocalPageTransition(layout);
                continue;
            }
            var clock=pair.Value;
            var complete=clock.Advance(elapsed);
            layout.LocalPageTransitionProgress=(float)clock.Progress;
            if(!complete)
            {
                propertyChanged?.Invoke(layout,"PageTransitionProgress",DynValue.NewNumber(layout.LocalPageTransitionProgress));
                continue;
            }
            layout.LocalPageTransitionActive=false;
            layout.LocalPageTransitionProgress=1;
            var target=layout.LocalPageTransitionToId;
            localPageTransitions.Remove(pair.Key);
            layout.LocalPageTransitionFromId=null;layout.LocalPageTransitionToId=null;
            propertyChanged?.Invoke(layout,"PageTransitionProgress",DynValue.NewNumber(1));
            if(target is not null && instances.ContainsKey(layout.Id)&&GetCurrentPage(layout)?.Id==target&&!localPageTransitions.ContainsKey(layout.Id))QueueLocalPageVisibilitySignal(layout,"Stopped",target);
        }
    }

    private void CancelLocalPageTransition(SceneNode layout)
    {
        var wasActive=layout.LocalPageTransitionActive;
        if(localPageTransitions.Remove(layout.Id,out var clock))clock.Cancel();
        layout.LocalPageTransitionActive=false;
        layout.LocalPageTransitionFromId=null;layout.LocalPageTransitionToId=null;
        layout.LocalPageTransitionProgress=0;
        if(wasActive)propertyChanged?.Invoke(layout,"PageTransitionProgress",DynValue.NewNumber(0));
    }

    private void CancelLocalPageTransitions()
    {
        foreach(var layout in KnownNodes().Where(node=>node.Type=="UIPageLayout"))CancelLocalPageTransition(layout);
        localPageTransitions.Clear();
    }
}

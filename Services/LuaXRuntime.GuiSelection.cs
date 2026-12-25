using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private Func<IReadOnlyList<LocalGuiSelectionCandidate>>? localGuiSelectionHost;
    private SceneNode? localSelectedGui;
    private bool localGuiNavigationEnabled=true,localAutoSelectGuiEnabled=true;
    public void SetLocalGuiSelectionHost(Func<IReadOnlyList<LocalGuiSelectionCandidate>>? host)
    {
        localGuiSelectionHost=host;SetLocalSelectedGui(null,"None");
    }
    private static bool IsLocalGuiSelectionMember(SceneNode node,string name)=>LocalGuiSelectionCandidate.GroupType(node)&&(name.Equals("SelectionGroup",StringComparison.OrdinalIgnoreCase)||LocalGuiSelectionCandidate.GroupBehaviorMember(name) is not null||node.Type!="ScreenGui"&&(name.ToLowerInvariant() is ("selectable" or "selectionorder")||LocalGuiSelectionCandidate.DirectionMember(name) is not null));
    private DynValue GetLocalGuiSelectionProperty(SceneNode node,string name)
    {
        if(name.Equals("SelectionGroup",StringComparison.OrdinalIgnoreCase))return DynValue.NewBoolean(node.GuiSelectionGroup);
        if(LocalGuiSelectionCandidate.GroupBehaviorMember(name) is {} behavior)return DynValue.NewString(LocalGuiSelectionCandidate.GroupBehavior(node,behavior));
        if(LocalGuiSelectionCandidate.DirectionMember(name) is {} member)return GetObjectValueReference(node.GuiDirectionLinks?.GetValueOrDefault(member)??string.Empty);
        return name.Equals("Selectable",StringComparison.OrdinalIgnoreCase)?DynValue.NewBoolean(LocalGuiSelectionCandidate.Selectable(node)):DynValue.NewNumber(node.GuiSelectionOrder);
    }
    private DynValue SetLocalGuiSelectionProperty(SceneNode node,string name,DynValue value)
    {
        if(!instances.ContainsKey(node.Id))throw new ScriptRuntimeException("GUI object is no longer live.");
        if(name.Equals("SelectionGroup",StringComparison.OrdinalIgnoreCase))
        {
            if(value.Type!=DataType.Boolean)throw new ScriptRuntimeException("SelectionGroup requires a boolean.");
            if(node.GuiSelectionGroup!=value.Boolean){node.GuiSelectionGroup=value.Boolean;NotifyPropertyChanged(node,"SelectionGroup",value);}
            return DynValue.Nil;
        }
        if(LocalGuiSelectionCandidate.GroupBehaviorMember(name) is {} behavior)
        {
            if(value.Type!=DataType.String||value.String is not ("Escape" or "Stop"))throw new ScriptRuntimeException(behavior+" requires Escape or Stop.");
            if(LocalGuiSelectionCandidate.GroupBehavior(node,behavior)!=value.String)
            {
                LocalGuiSelectionCandidate.SetGroupBehavior(node,behavior,value.String);NotifyPropertyChanged(node,behavior,value);
            }
            return DynValue.Nil;
        }
        if(LocalGuiSelectionCandidate.DirectionMember(name) is {} member)
        {
            var target=value.IsNil()?null:ReadLiveInstance(value);
            if(!value.IsNil()&&(target is null||!LocalGuiSelectionCandidate.ReferenceType(target)))throw new ScriptRuntimeException(member+" requires a GuiObject or nil.");
            var links=node.GuiDirectionLinks??=new();var id=target?.Id??string.Empty;
            var previous=links.GetValueOrDefault(member)??string.Empty;
            links[member]=id;
            if(previous!=id)NotifyPropertyChanged(node,member,value);
            return DynValue.Nil;
        }
        if(name.Equals("Selectable",StringComparison.OrdinalIgnoreCase))
        {
            if(value.Type!=DataType.Boolean)throw new ScriptRuntimeException("Selectable requires a boolean.");
            if(LocalGuiSelectionCandidate.Selectable(node)==value.Boolean)return DynValue.Nil;
            node.GuiSelectable=value.Boolean;name="Selectable";
        }
        else
        {
            if(value.Type!=DataType.Number||!double.IsFinite(value.Number)||value.Number!=Math.Truncate(value.Number)||value.Number<int.MinValue||value.Number>int.MaxValue)throw new ScriptRuntimeException("SelectionOrder requires an integer.");
            if(node.GuiSelectionOrder==(int)value.Number)return DynValue.Nil;
            node.GuiSelectionOrder=(int)value.Number;name="SelectionOrder";
        }
        NotifyPropertyChanged(node,name,value);
        return DynValue.Nil;
    }
    private LocalGuiSelectionCandidate[] LocalSelectionCandidates()=>localGuiSelectionHost?.Invoke().Where(candidate=>candidate.Valid&&IsRenderedLocalGui(candidate.Node)&&candidate.Node.Type!="ScreenGui").DistinctBy(candidate=>candidate.Node.Id).ToArray()??[];
    public LocalGuiSelectionCandidate? GetLocalSelectedGuiCandidate()
    {
        if(localSelectedGui is null)return null;
        var candidate=LocalSelectionCandidates().FirstOrDefault(item=>ReferenceEquals(item.Node,localSelectedGui));
        if(candidate is null)SetLocalSelectedGui(null,"None");
        return candidate;
    }
    private DynValue GetLocalSelectedGui()=>localSelectedGui is {} node&&instances.TryGetValue(node.Id,out var instance)&&IsRenderedLocalGui(node)?DynValue.NewTable(instance):DynValue.Nil;
    private void SetLocalSelectedGui(SceneNode? node,string direction)
    {
        if(ReferenceEquals(localSelectedGui,node))return;
        CancelLocalSelectedActivations();
        var previous=localSelectedGui;localSelectedGui=node;
        if(previous is not null)QueueLocalGuiSelectionEvent(previous,"SelectionLost",direction);
        if(node is not null)QueueLocalGuiSelectionEvent(node,"SelectionGained",direction);
        QueueLocalGuiSelectionChanged(previous,node);
        QueueLocalGuiProperty("SelectedObject");
    }
    private void QueueLocalGuiSelectionChanged(SceneNode? previous,SceneNode? next)
    {
        DynValue Reference(SceneNode? node)=>node is not null&&instances.TryGetValue(node.Id,out var instance)?DynValue.NewTable(instance):DynValue.Nil;
        var oldValue=Reference(previous);var newValue=Reference(next);
        var visited=new HashSet<string>(StringComparer.Ordinal);
        void Bubble(SceneNode? selection)
        {
            for(var current=selection;current is not null;current=FindParentNode(current))
            {
                if(!IsLocalGuiGeometryType(current)||!visited.Add(current.Id)||!instances.ContainsKey(current.Id)
                    ||!bindableEventCallbacks.TryGetValue(RemoteSignalKey(current.Id,"SelectionChanged"),out var listeners))continue;
                var payload=new[]{DynValue.NewBoolean(ReferenceEquals(current,next)),oldValue,newValue};
                foreach(var listener in listeners.ToArray())
                    if(listener.Connected&&IsTaskOwnerActive(listener.Owner))scheduledTasks.Add(new ScheduledTask(listener.Owner,script.CreateCoroutine(listener.Function),payload,0,true){SourceConnection=listener});
            }
        }
        Bubble(previous);Bubble(next);
    }
    private void QueueLocalGuiSelectionEvent(SceneNode node,string name,string direction)
    {
        if(!instances.ContainsKey(node.Id)||!bindableEventCallbacks.TryGetValue(RemoteSignalKey(node.Id,name),out var listeners))return;
        foreach(var listener in listeners.ToArray())
            if(listener.Connected&&IsTaskOwnerActive(listener.Owner))scheduledTasks.Add(new ScheduledTask(listener.Owner,script.CreateCoroutine(listener.Function),[DynValue.NewString(direction)],0,true){SourceConnection=listener});
    }
    private bool IsBelowLocalSelectionParent(SceneNode node,SceneNode parent)
    {
        for(var current=FindParentNode(node);current is not null;current=FindParentNode(current))if(ReferenceEquals(current,parent))return true;
        return false;
    }
    private SceneNode? FirstLocalSelectable(IEnumerable<LocalGuiSelectionCandidate> candidates)=>candidates.Where(candidate=>LocalGuiSelectionCandidate.Selectable(candidate.Node)&&candidate.Node.GuiInteractable).OrderBy(candidate=>candidate.Node.GuiSelectionOrder).Select(candidate=>candidate.Node).FirstOrDefault();
    private DynValue SelectLocalGui(Table service,CallbackArguments args)
    {
        var index=GetServiceMethodArgumentIndex(service,args);
        if(args.Count!=index+1||ReadLiveInstance(args[index]) is not {} parent||GetLocalPlayerNode() is not {} player||player.Children.FirstOrDefault(child=>child.Type=="PlayerGui") is not {} root||!ReferenceEquals(root,parent)&&!IsBelowLocalSelectionParent(parent,root))throw new ScriptRuntimeException("GuiService:Select requires the local PlayerGui or a descendant.");
        SetLocalSelectedGui(FirstLocalSelectable(LocalSelectionCandidates().Where(candidate=>IsBelowLocalSelectionParent(candidate.Node,parent))),"None");
        return DynValue.Nil;
    }
    private DynValue SetLocalGuiSelectionServiceProperty(string name,DynValue value)
    {
        if(name=="SelectedObject")
        {
            if(value.IsNil()){SetLocalSelectedGui(null,"None");return DynValue.Nil;}
            if(ReadLiveInstance(value) is not {} node||!IsLocalGuiGeometryType(node)||node.Type=="ScreenGui")throw new ScriptRuntimeException("SelectedObject requires a local GuiObject or nil.");
            SetLocalSelectedGui(LocalSelectionCandidates().Any(candidate=>ReferenceEquals(candidate.Node,node))?node:null,"None");
            return DynValue.Nil;
        }
        if(name is not ("GuiNavigationEnabled" or "AutoSelectGuiEnabled")||value.Type!=DataType.Boolean)throw new ScriptRuntimeException("Invalid local GuiService selection property.");
        if(name=="GuiNavigationEnabled")
        {
            if(localGuiNavigationEnabled==value.Boolean)return DynValue.Nil;
            localGuiNavigationEnabled=value.Boolean;
            if(!localGuiNavigationEnabled)CancelLocalSelectedActivations();
        }
        else
        {
            if(localAutoSelectGuiEnabled==value.Boolean)return DynValue.Nil;
            localAutoSelectGuiEnabled=value.Boolean;
        }
        QueueLocalGuiProperty(name);return DynValue.Nil;
    }
    public bool CanHandleLocalGuiNavigation(string key)=>localGuiNavigationEnabled&&localGuiSelectionHost is not null&&
        (key is not ("ButtonSelect" or "DPadUp" or "DPadDown" or "DPadLeft" or "DPadRight" or "ButtonL1" or "ButtonR1") || gamepadAvailable&&localNavigationGamepadEnabled)&&
        ((key is "BackSlash" or "ButtonSelect")&&localAutoSelectGuiEnabled||localSelectedGui is not null&&(key is ("Up" or "Down" or "Left" or "Right" or "DPadUp" or "DPadDown" or "DPadLeft" or "DPadRight")||key is ("ButtonL1" or "ButtonR1")&&FindLocalPageGamepadTarget(localSelectedGui,key) is not null));
    public bool HandleLocalGuiNavigation(string key)
    {
        if(!CanHandleLocalGuiNavigation(key))return false;
        var candidates=LocalSelectionCandidates();
        if(key is "BackSlash" or "ButtonSelect")
        {
            if(localSelectedGui is not null){SetLocalSelectedGui(null,"None");return true;}
            if(FirstLocalSelectable(candidates) is not {} first)return false;
            SetLocalSelectedGui(first,"None");return true;
        }
        var current=candidates.FirstOrDefault(candidate=>ReferenceEquals(candidate.Node,localSelectedGui));
        if(current is null){SetLocalSelectedGui(null,"None");return false;}
        if(TryNavigateLocalPageGamepad(current.Node,key))return true;
        if(key is "ButtonL1" or "ButtonR1")return false;
        var direction=key.StartsWith("DPad",StringComparison.Ordinal)?key[4..]:key;
        if(LocalGuiSelectionCandidate.DirectionalWithinGroups(current,candidates,direction,FindParentNode) is {} target)SetLocalSelectedGui(target.Node,direction);
        return true;
    }
    private void ResetLocalGuiSelection(){CancelLocalSelectedActivations();localSelectedGui=null;localGuiNavigationEnabled=localAutoSelectGuiEnabled=true;}
}

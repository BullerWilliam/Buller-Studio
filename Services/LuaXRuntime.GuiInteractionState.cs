using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private readonly Dictionary<string,(SceneNode Node,string State)> localGuiInteractionStates=new(StringComparer.Ordinal);

    private static bool LocalGuiActive(SceneNode node)=>node.GuiActive ?? (node.Type is "TextButton" or "ImageButton");

    private static bool IsLocalGuiInteractionMember(SceneNode node,string name)=>IsLocalGuiGeometryType(node) && node.Type!="ScreenGui"
        && (name.Equals("Interactable",StringComparison.OrdinalIgnoreCase) || name.Equals("GuiState",StringComparison.OrdinalIgnoreCase) || name.Equals("Active",StringComparison.OrdinalIgnoreCase));

    private void InstallLocalGuiStateEnum(Table enums)
    {
        var table=new Table(script);
        foreach(var name in new[]{"Idle","Hover","Press","NonInteractable"}) table.Set(name,DynValue.NewString(name));
        table.ReadOnly=true;
        enums.Set("GuiState",DynValue.NewTable(table));
    }

    private string LocalGuiState(SceneNode node)=>!node.GuiInteractable?"NonInteractable":
        node.Visible && localGuiInteractionStates.TryGetValue(node.Id,out var state)?state.State:"Idle";

    private DynValue GetLocalGuiInteractionProperty(SceneNode node,string name)=>name.Equals("Interactable",StringComparison.OrdinalIgnoreCase)
        ? DynValue.NewBoolean(node.GuiInteractable):name.Equals("Active",StringComparison.OrdinalIgnoreCase)
            ? DynValue.NewBoolean(LocalGuiActive(node)):DynValue.NewString(LocalGuiState(node));

    private DynValue SetLocalGuiInteractionProperty(SceneNode node,string name,DynValue value)
    {
        if(name.Equals("GuiState",StringComparison.OrdinalIgnoreCase)) throw new ScriptRuntimeException("GuiState is read-only.");
        if(name.Equals("Active",StringComparison.OrdinalIgnoreCase))
        {
            if(!instances.ContainsKey(node.Id)) throw new ScriptRuntimeException("GUI object is no longer live.");
            if(value.Type!=DataType.Boolean) throw new ScriptRuntimeException("Active requires a boolean.");
            if(LocalGuiActive(node)==value.Boolean) return DynValue.Nil;
            node.GuiActive=value.Boolean;
            NotifyPropertyChanged(node,"Active",value);
            return DynValue.Nil;
        }
        if(!instances.ContainsKey(node.Id)) throw new ScriptRuntimeException("GUI object is no longer live.");
        if(value.Type!=DataType.Boolean) throw new ScriptRuntimeException("Interactable requires a boolean.");
        if(node.GuiInteractable==value.Boolean) return DynValue.Nil;
        var before=LocalGuiState(node);
        node.GuiInteractable=value.Boolean;
        if(!node.GuiInteractable && localGuiSecondaryPressedId==node.Id)CancelLocalGuiSecondaryPress();
        if(!node.GuiInteractable && localGuiPrimaryPressedId==node.Id)CancelLocalGuiPrimaryPress();
        if(!node.GuiInteractable)CancelLocalSelectedActivationFor(node.Id);
        localGuiInteractionStates.Remove(node.Id);
        NotifyPropertyChanged(node,"Interactable",DynValue.NewBoolean(node.GuiInteractable));
        var after=LocalGuiState(node);
        if(before!=after && instances.ContainsKey(node.Id)) NotifyPropertyChanged(node,"GuiState",DynValue.NewString(after));
        return DynValue.Nil;
    }

    public void UpdateLocalGuiStateSamples(IEnumerable<(SceneNode Node,string State)> samples)
    {
        var next=new Dictionary<string,(SceneNode Node,string State)>(StringComparer.Ordinal);
        foreach(var sample in samples)
            if(sample.State is "Hover" or "Press" && instances.ContainsKey(sample.Node.Id)
                && IsGuiObject(sample.Node) && sample.Node.Visible && sample.Node.GuiInteractable)
                next[sample.Node.Id]=sample;
        if(next.Count==0 && localGuiInteractionStates.Count==0) return;
        var previous=localGuiInteractionStates.ToDictionary(pair=>pair.Key,pair=>pair.Value,StringComparer.Ordinal);
        localGuiInteractionStates.Clear();
        foreach(var pair in next) localGuiInteractionStates[pair.Key]=pair.Value;
        foreach(var id in previous.Keys.Union(next.Keys,StringComparer.Ordinal))
        {
            var hadState=previous.TryGetValue(id,out var before);
            var hasState=next.TryGetValue(id,out var after);
            var node=hasState?after.Node:before.Node;
            if(!instances.ContainsKey(id) || !node.GuiInteractable) continue;
            var oldState=hadState?before.State:"Idle";
            var newState=LocalGuiState(node);
            if(oldState!=newState) NotifyPropertyChanged(node,"GuiState",DynValue.NewString(newState));
        }
    }

    private static bool IsAutoButtonColorMember(SceneNode node,string name)=>node.Type is ("TextButton" or "ImageButton") && name.Equals("AutoButtonColor",StringComparison.OrdinalIgnoreCase);

    private DynValue SetAutoButtonColor(SceneNode node,DynValue value)
    {
        if(!instances.ContainsKey(node.Id)) throw new ScriptRuntimeException("GUI button is no longer live.");
        if(value.Type!=DataType.Boolean) throw new ScriptRuntimeException("AutoButtonColor requires a boolean.");
        if(node.AutoButtonColor==value.Boolean) return DynValue.Nil;
        node.AutoButtonColor=value.Boolean;
        NotifyPropertyChanged(node,"AutoButtonColor",value);
        return DynValue.Nil;
    }

    private bool IsBlockedGuiButton(string id)=>FindNode(id) is { Type: "TextButton" or "ImageButton", GuiInteractable:false } node
        && node.Id==id;
}

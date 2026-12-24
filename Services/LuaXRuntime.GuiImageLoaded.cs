using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private Func<SceneNode,bool>? localImageLoadedProvider;
    private readonly Dictionary<string,(string Asset,bool Reported,bool Latest)> localImageLoadedReads=new(StringComparer.Ordinal);

    public void SetLocalImageLoadedProvider(Func<SceneNode,bool>? provider)
    {
        localImageLoadedProvider=provider;
        localImageLoadedReads.Clear();
    }

    private static bool IsLocalImageLoadedMember(SceneNode node,string name)=>node.Type is ("ImageLabel" or "ImageButton") && name.Equals("IsLoaded",StringComparison.OrdinalIgnoreCase);

    private static bool IsLocalImageUriMember(SceneNode node,string name)=>node.Type is ("ImageLabel" or "ImageButton") && name.Equals("Image",StringComparison.OrdinalIgnoreCase);

    private DynValue SetLocalImageUri(SceneNode node,DynValue value)
    {
        if(!instances.ContainsKey(node.Id))throw new ScriptRuntimeException("Image GUI object is no longer live.");
        if(value.Type!=DataType.String)throw new ScriptRuntimeException("Image requires an asset URI string.");
        var previous=GetLocalGuiImageContent(node);
        if(node.Asset==value.String&&!localGuiImageBindings.ContainsKey(node.Id))return DynValue.Nil;
        ClearLocalGuiImageBinding(node);node.Asset=value.String;
        NotifyPropertyChanged(node,"Image",value);
        var next=GetLocalGuiImageContent(node);
        if(!GuiImageContentEqual(previous,next))NotifyPropertyChanged(node,"ImageContent",next);
        return DynValue.Nil;
    }

    private bool ReadLocalImageLoaded(SceneNode node)=>localGuiImageBindings.TryGetValue(node.Id,out var binding)?ReadGuiImageContentFrame(binding.Content).Frame is {Valid:true}:!string.IsNullOrWhiteSpace(node.Asset)&&localImageLoadedProvider?.Invoke(node)==true;

    private DynValue GetLocalImageLoaded(SceneNode node)
    {
        if(!instances.ContainsKey(node.Id))return DynValue.NewBoolean(false);
        var loaded=ReadLocalImageLoaded(node);
        var reported=localImageLoadedReads.TryGetValue(node.Id,out var previous)?previous.Reported:loaded;
        localImageLoadedReads[node.Id]=(node.Asset,reported,loaded);
        return DynValue.NewBoolean(loaded);
    }

    private void PollLocalImageLoadedChanges()
    {
        foreach(var entry in localImageLoadedReads.ToArray())
        {
            if(!instances.ContainsKey(entry.Key)||FindScriptNode(entry.Key) is not { } node)
            {
                localImageLoadedReads.Remove(entry.Key);
                continue;
            }
            var (asset,reported,latest)=entry.Value;
            if(asset!=node.Asset||localGuiImageBindings.ContainsKey(node.Id)||string.IsNullOrEmpty(node.Asset))latest=ReadLocalImageLoaded(node);
            localImageLoadedReads[node.Id]=(node.Asset,latest,latest);
            if(reported==latest)continue;
            FirePropertyChangedSignal(node,"IsLoaded");
            if(instances.ContainsKey(node.Id))FireValueChanged(node,DynValue.NewString("IsLoaded"));
        }
    }
}

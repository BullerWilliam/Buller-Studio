using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private sealed record GuiImageBinding(SceneNode Node,Table Content,long Revision);
    private readonly Dictionary<string,GuiImageBinding> localGuiImageBindings=new(StringComparer.Ordinal);
    private static bool IsLocalGuiImageContentMember(SceneNode node,string name)=>node.Type is ("ImageLabel" or "ImageButton")&&name.Equals("ImageContent",StringComparison.OrdinalIgnoreCase);

    private static string GuiImageUri(string asset)
    {
        if(string.IsNullOrEmpty(asset))return string.Empty;
        if(LocalImageAdornmentAsset.LocalPath(asset) is {} local)return "rbxasset://"+local;
        if(asset.Contains(":",StringComparison.Ordinal))return asset;
        return LocalImageAdornmentAsset.LocalPath("assets/"+asset) is {} relative?"rbxasset://"+relative:asset;
    }
    private DynValue GetLocalGuiImageContent(SceneNode node)=>localGuiImageBindings.TryGetValue(node.Id,out var binding)
        ?DynValue.NewTable(binding.Content):MakeUriContent(GuiImageUri(node.Asset));

    private (LocalGuiImageFrame? Frame,long Revision) ReadGuiImageContentFrame(Table content)
    {
        if(objectContents.TryGetValue(content,out var objectHandle)&&editableImages.TryGetValue(objectHandle,out var image))
            return (image.Pixels is {} pixels?new(image.Width,image.Height,pixels):null,image.Revision);
        if(opaqueImageContents.TryGetValue(content,out var opaque))return (opaque.Pixels is {} snapshot?new(opaque.Width,opaque.Height,snapshot):null,0);
        return (null,0);
    }
    private bool GuiImageContentEqual(DynValue left,DynValue right)
    {
        if(left.Type!=DataType.Table||right.Type!=DataType.Table)return false;
        if(ReferenceEquals(left.Table,right.Table))return true;
        if(uriContents.TryGetValue(left.Table,out var first)&&uriContents.TryGetValue(right.Table,out var second))return GuiImageUri(first.Uri)==GuiImageUri(second.Uri);
        return objectContents.TryGetValue(left.Table,out var a)&&objectContents.TryGetValue(right.Table,out var b)&&ReferenceEquals(a,b);
    }
    private DynValue SetLocalGuiImageContent(SceneNode node,DynValue value)
    {
        if(!instances.ContainsKey(node.Id))throw new ScriptRuntimeException("Image GUI object is no longer live.");
        if(value.Type!=DataType.Table)throw new ScriptRuntimeException("ImageContent requires local Content.");
        var oldContent=GetLocalGuiImageContent(node);
        var oldAsset=node.Asset;
        if(uriContents.TryGetValue(value.Table,out var uri))
        {
            if(GuiImageContentEqual(oldContent,value))return DynValue.Nil;
            ClearLocalGuiImageBinding(node);node.Asset=uri.Uri;
        }
        else
        {
            var (frame,revision)=ReadGuiImageContentFrame(value.Table);
            if(frame is not {Valid:true})throw new ScriptRuntimeException("ImageContent requires a live local EditableImage, opaque image, or URI Content.");
            if(GuiImageContentEqual(oldContent,value))return DynValue.Nil;
            node.Asset=string.Empty;node.LocalGuiImageFrame=frame;
            localGuiImageBindings[node.Id]=new(node,value.Table,revision);
        }
        if(oldAsset!=node.Asset)NotifyPropertyChanged(node,"Image",DynValue.NewString(node.Asset));
        NotifyPropertyChanged(node,"ImageContent",GetLocalGuiImageContent(node));
        return DynValue.Nil;
    }
    private bool ClearLocalGuiImageBinding(SceneNode node)
    {
        node.LocalGuiImageFrame=null;
        return localGuiImageBindings.Remove(node.Id);
    }
    private void ClearLocalGuiImageBindings()
    {
        foreach(var binding in localGuiImageBindings.Values)binding.Node.LocalGuiImageFrame=null;
        localGuiImageBindings.Clear();
    }
    private void CloneLocalGuiImageBindings(Dictionary<string,string> renewedIds,SceneNode[] clonedNodes)
    {
        foreach(var pair in renewedIds)
            if(localGuiImageBindings.TryGetValue(pair.Key,out var binding)&&clonedNodes.FirstOrDefault(node=>node.Id==pair.Value) is {} clone)
            {
                var (frame,revision)=ReadGuiImageContentFrame(binding.Content);
                clone.LocalGuiImageFrame=frame;
                localGuiImageBindings[clone.Id]=new(clone,binding.Content,revision);
            }
    }
    private void PollLocalGuiImageContentChanges()
    {
        SceneNode? refresh=null;
        foreach(var (id,binding) in localGuiImageBindings.ToArray())
        {
            if(!instances.ContainsKey(id)){ClearLocalGuiImageBinding(binding.Node);continue;}
            var (frame,revision)=ReadGuiImageContentFrame(binding.Content);
            if(revision==binding.Revision&&(frame is null)==(binding.Node.LocalGuiImageFrame is null))continue;
            binding.Node.LocalGuiImageFrame=frame;
            localGuiImageBindings[id]=binding with {Revision=revision};
            if(IsAttached(binding.Node))refresh??=binding.Node;
        }
        if(refresh is not null)propertyChanged?.Invoke(refresh,"LocalGuiImagePixels",DynValue.Nil);
    }
}

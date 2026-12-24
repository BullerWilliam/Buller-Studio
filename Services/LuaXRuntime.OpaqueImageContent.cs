using System.Runtime.CompilerServices;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private sealed class LocalOpaqueImage(int width,int height,byte[] pixels)
    {
        public int Width { get; }=width;
        public int Height { get; }=height;
        public byte[]? Pixels { get; set; }=pixels;
    }

    private const int LocalOpaqueImageLimit=128;
    private const long LocalOpaqueByteLimit=8L*LocalBufferLimit;
    private readonly ConditionalWeakTable<Table,LocalOpaqueImage> opaqueImageContents=new();
    private readonly List<LocalOpaqueImage> opaqueImageStorage=[];
    private long localOpaqueImageBytes;

    private void ClearLocalOpaqueImageContents()
    {
        foreach(var content in opaqueImageStorage) content.Pixels=null;
        opaqueImageStorage.Clear();
        localOpaqueImageBytes=0;
    }

    private void InstallLocalCreateContentResult(Table enums)
    {
        var items=new Table(script);
        foreach(var name in new[]{"Success","PermissionDenied","UploadFailed","StorageLimitExceeded","Unknown"})
            items.Set(name,DynValue.NewString(name));
        items.ReadOnly=true;
        enums.Set("CreateContentResult",DynValue.NewTable(items));
    }

    private Table ReadLocalEditableContentArgument(Table service,CallbackArguments args)
    {
        var index=GetServiceMethodArgumentIndex(service,args);
        if(args.Count<index+1 || args.Count>index+2 || args[index].Type!=DataType.Table)
            throw new ScriptRuntimeException("Expected local editable Content and optional empty options.");
        if(args.Count==index+2 && !args[index+1].IsNil())
        {
            var options=args[index+1];
            if(options.Type!=DataType.Table || runtimeTypeTags.TryGetValue(options.Table,out _) || options.Table.Pairs.Any())
                throw new ScriptRuntimeException("Local editable Content creation does not support options.");
        }
        return args[index].Table;
    }

    private void InstallLocalOpaqueImageMethods(Table service)
    {
        service.Set("CreateDataModelContentAsync",DynValue.NewCallback((_,args)=>
        {
            var content=ReadLocalEditableContentArgument(service,args);
            if(!objectContents.TryGetValue(content,out var sourceObject))
                throw new ScriptRuntimeException("CreateDataModelContentAsync requires Content containing a local EditableImage or EditableMesh.");
            if(localEditableMeshes.TryGetValue(sourceObject,out var mesh))return CreateLocalOpaqueMesh(mesh);
            if(!editableImages.TryGetValue(sourceObject,out var source))
                throw new ScriptRuntimeException("CreateDataModelContentAsync requires Content containing a local EditableImage or EditableMesh.");
            var pixels=LiveEditablePixels(source);
            if(opaqueImageStorage.Count>=LocalOpaqueImageLimit || localOpaqueImageBytes+pixels.LongLength>LocalOpaqueByteLimit)
                return DynValue.NewTuple(DynValue.NewString("StorageLimitExceeded"),MakeUriContent(string.Empty));
            var snapshot=new LocalOpaqueImage(source.Width,source.Height,(byte[])pixels.Clone());
            var handle=NewContentHandle();
            opaqueImageContents.Add(handle,snapshot);
            opaqueImageStorage.Add(snapshot);
            localOpaqueImageBytes+=pixels.LongLength;
            return DynValue.NewTuple(DynValue.NewString("Success"),DynValue.NewTable(handle));
        }));
        service.Set("CreateEditableImageAsync",DynValue.NewCallback((_,args)=>
        {
            var content=ReadLocalEditableContentArgument(service,args);
            if(objectContents.TryGetValue(content,out var image) && editableImages.TryGetValue(image,out var source))
                return AllocateLocalEditableImage(source.Width,source.Height,LiveEditablePixels(source));
            if(opaqueImageContents.TryGetValue(content,out var opaque))
                return AllocateLocalEditableImage(opaque.Width,opaque.Height,opaque.Pixels ??
                    throw new ScriptRuntimeException("Opaque image Content has expired with its local session."));
            if(uriContents.TryGetValue(content,out var uri) && uri.Uri.StartsWith("rbxasset://assets/",StringComparison.OrdinalIgnoreCase))
            {
                try
                {
                    var decoded=LocalPngImageContent.ReadRegistered(project,uri.Uri);
                    return AllocateLocalEditableImage(decoded.Width,decoded.Height,decoded.Pixels);
                }
                catch(Exception error) when(error is System.IO.IOException or UnauthorizedAccessException or System.IO.InvalidDataException or ArgumentException or FormatException or NotSupportedException)
                {
                    throw new ScriptRuntimeException("Unable to load the registered local PNG asset.");
                }
            }
            throw new ScriptRuntimeException("CreateEditableImageAsync supports local EditableImage, opaque image, or registered PNG Content.");
        }));
    }
}

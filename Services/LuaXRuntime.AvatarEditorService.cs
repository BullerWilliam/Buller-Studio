using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private Table? localAvatarAssetTypeEnum;

    private Table CreateLocalAvatarEditorService()
    {
        var service=new Table(script);
        runtimeTypeTags.Add(service,new LuaXTypeTag("AvatarEditorService"));
        service.Set("Name",DynValue.NewString("AvatarEditorService"));
        service.Set("ClassName",DynValue.NewString("AvatarEditorService"));
        service.Set("IsA",DynValue.NewCallback((_,args)=>
        {
            var i=GetServiceMethodArgumentIndex(service,args);
            return DynValue.NewBoolean(args.Count==i+1&&args[i].Type==DataType.String&&
                args[i].String is "Object" or "Instance" or "AvatarEditorService");
        }));
        service.Set("GetAccessoryType",DynValue.NewCallback((_,args)=>
        {
            var i=GetServiceMethodArgumentIndex(service,args);
            if(args.Count!=i+1||args[i].Type!=DataType.Table||localAvatarAssetTypeEnum is not {} group||
                !IsCatalogEnumHandle(args[i].Table)||!IsTypedValue(args[i],"EnumItem")||
                args[i].Table.Get("Name") is not { Type:DataType.String } name||
                group.Get(name.String) is not { Type:DataType.Table } canonical||!ReferenceEquals(canonical.Table,args[i].Table))
                throw new ScriptRuntimeException("GetAccessoryType expects a genuine Enum.AvatarAssetType item.");
            var category=name.String switch
            {
                "Hat"=>"Hat", "HairAccessory"=>"Hair", "FaceAccessory"=>"Face", "NeckAccessory"=>"Neck",
                "ShoulderAccessory"=>"Shoulder", "FrontAccessory"=>"Front", "BackAccessory"=>"Back", "WaistAccessory"=>"Waist",
                "TShirtAccessory"=>"TShirt", "ShirtAccessory"=>"Shirt", "PantsAccessory"=>"Pants", "JacketAccessory"=>"Jacket",
                "SweaterAccessory"=>"Sweater", "ShortsAccessory"=>"Shorts", "LeftShoeAccessory"=>"LeftShoe", "RightShoeAccessory"=>"RightShoe",
                "DressSkirtAccessory"=>"DressSkirt", "EyebrowAccessory"=>"Eyebrow", "EyelashAccessory"=>"Eyelash",
                _=>"Unknown"
            };
            return DynValue.NewString(category);
        }));
        service.ReadOnly=true;
        return service;
    }
}

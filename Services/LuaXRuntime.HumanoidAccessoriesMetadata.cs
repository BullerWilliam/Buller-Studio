using System.Globalization;
using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private const int MaxDescriptionAccessories=200;
    private static readonly Dictionary<string,string> RigidAccessoryProperties=new(StringComparer.Ordinal)
    {
        ["Back"]="BackAccessory",["Face"]="FaceAccessory",["Front"]="FrontAccessory",["Hair"]="HairAccessory",
        ["Hat"]="HatAccessory",["Neck"]="NeckAccessory",["Shoulder"]="ShouldersAccessory",["Waist"]="WaistAccessory"
    };
    private sealed record LocalAccessoryRow(long AssetId,string AccessoryType,int? Order,float Puffiness=0)
    {
        internal bool IsLayered=>Order.HasValue;
    }
    private readonly HashSet<string> changingDescriptionAccessories=new(StringComparer.Ordinal);
    private static bool ValidAccessoryId(long id)=>id>0&&id<=9007199254740991L;
    private static bool AssetAccessoryChild(SceneNode child)=>child.Type=="AccessoryDescription"&&string.IsNullOrEmpty(child.ObjectValueId)&&
        child.AvatarDescriptionPart is {AssetId:>0} data&&(data.IsLayered||RigidAccessoryProperties.ContainsKey(data.AccessoryType));

    private static LocalAccessoryRow ChildAccessoryRow(SceneNode child)
    {
        var data=child.AvatarDescriptionPart!;
        if(!ValidAccessoryId(data.AssetId)||!AvatarDescriptionPartData.AccessoryTypes.Contains(data.AccessoryType)||!float.IsFinite(data.Puffiness))
            throw new ScriptRuntimeException("Invalid authored accessory metadata.");
        return new(data.AssetId,data.AccessoryType,data.IsLayered?data.Order:null,data.IsLayered?data.Puffiness:0);
    }

    private static void AddLocalAccessoryRow(List<LocalAccessoryRow> rows,Dictionary<long,LocalAccessoryRow> index,LocalAccessoryRow row)
    {
        if(index.TryGetValue(row.AssetId,out var previous))
        {
            if(previous!=row)throw new ScriptRuntimeException("Conflicting accessory metadata for the same asset ID.");
            return;
        }
        if(rows.Count>=MaxDescriptionAccessories)throw new ScriptRuntimeException("Local accessory metadata limit exceeded.");
        rows.Add(row);index[row.AssetId]=row;
    }

    private static List<LocalAccessoryRow> SnapshotLocalAccessories(SceneNode node,bool includeLayered,bool includeRigid)
    {
        var rows=new List<LocalAccessoryRow>();var index=new Dictionary<long,LocalAccessoryRow>();
        if(includeLayered)
            foreach(var child in node.Children.Where(c=>AssetAccessoryChild(c)&&c.AvatarDescriptionPart!.IsLayered))
                AddLocalAccessoryRow(rows,index,ChildAccessoryRow(child));
        if(!includeRigid)return rows;
        foreach(var child in node.Children.Where(c=>AssetAccessoryChild(c)&&!c.AvatarDescriptionPart!.IsLayered))
            AddLocalAccessoryRow(rows,index,ChildAccessoryRow(child));
        var data=node.HumanoidDescription??new();
        foreach(var (type,property) in RigidAccessoryProperties)
        {
            var csv=data.GetAccessory(property);
            if(string.IsNullOrWhiteSpace(csv))continue;
            if(csv.Length>5000)throw new ScriptRuntimeException("Rigid accessory list is oversized.");
            foreach(var token in csv.Split(','))
            {
                if(!long.TryParse(token.Trim(),NumberStyles.None,CultureInfo.InvariantCulture,out long id)||!ValidAccessoryId(id))
                    throw new ScriptRuntimeException($"Invalid asset ID in {property}.");
                AddLocalAccessoryRow(rows,index,new(id,type,null));
            }
        }
        return rows;
    }
    private static List<LocalAccessoryRow> ReadLocalAccessoryRows(DynValue value,bool includeRigid)
    {
        if(value.Type!=DataType.Table||value.Table.Length>MaxDescriptionAccessories||
            value.Table.Pairs.Any(p=>p.Key.Type!=DataType.Number||p.Key.Number<1||p.Key.Number>value.Table.Length||Math.Truncate(p.Key.Number)!=p.Key.Number))
            throw new ScriptRuntimeException("SetAccessories expects a bounded dense array.");
        var rows=new List<LocalAccessoryRow>();var seen=new HashSet<long>();
        for(int i=1;i<=value.Table.Length;i++)
        {
            var item=value.Table.Get(i);
            if(item.Type!=DataType.Table||item.Table.Pairs.Any(p=>p.Key.Type!=DataType.String||p.Key.String is not ("AssetId" or "AccessoryType" or "Order" or "IsLayered" or "Puffiness")))
                throw new ScriptRuntimeException("Invalid accessory record.");
            var id=item.Table.Get("AssetId");var kind=item.Table.Get("AccessoryType");
            if(id.Type!=DataType.Number||!double.IsFinite(id.Number)||id.Number<1||id.Number>9007199254740991d||Math.Truncate(id.Number)!=id.Number||
                kind.Type!=DataType.String||!AvatarDescriptionPartData.AccessoryTypes.Contains(kind.String)||!seen.Add((long)id.Number))
                throw new ScriptRuntimeException("Expected a unique exact positive asset ID and AccessoryType.");
            var orderValue=item.Table.Get("Order");int? order=null;
            if(orderValue.Type!=DataType.Nil)
            {
                if(orderValue.Type!=DataType.Number||!double.IsFinite(orderValue.Number)||Math.Truncate(orderValue.Number)!=orderValue.Number||orderValue.Number<int.MinValue||orderValue.Number>int.MaxValue)
                    throw new ScriptRuntimeException("Layered Order requires a finite integer.");
                order=(int)orderValue.Number;
            }
            var flag=item.Table.Get("IsLayered");
            if(flag.Type!=DataType.Nil&&(flag.Type!=DataType.Boolean||flag.Boolean!=order.HasValue))
                throw new ScriptRuntimeException("IsLayered must agree with presence of Order.");
            if(!order.HasValue&&(!includeRigid||!RigidAccessoryProperties.ContainsKey(kind.String)))
                throw new ScriptRuntimeException("Rigid accessories require includeRigidAccessories and a supported rigid category.");
            var puff=item.Table.Get("Puffiness");float puffiness=0;
            if(puff.Type!=DataType.Nil)
            {
                if(puff.Type!=DataType.Number||!double.IsFinite(puff.Number)||Math.Abs(puff.Number)>float.MaxValue||!order.HasValue&&puff.Number!=0)
                    throw new ScriptRuntimeException("Invalid layered Puffiness.");
                puffiness=(float)puff.Number;
            }
            rows.Add(new((long)id.Number,kind.String,order,puffiness));
        }
        return rows;
    }
    private DynValue LocalAccessoryRowsTable(List<LocalAccessoryRow> rows)
    {
        var result=new Table(script);
        for(int i=0;i<rows.Count;i++)
        {
            var row=rows[i];var item=new Table(script);
            item.Set("AssetId",DynValue.NewNumber(row.AssetId));item.Set("AccessoryType",DynValue.NewString(row.AccessoryType));
            item.Set("IsLayered",DynValue.NewBoolean(row.IsLayered));
            if(row.Order.HasValue){item.Set("Order",DynValue.NewNumber(row.Order.Value));item.Set("Puffiness",DynValue.NewNumber(row.Puffiness));}
            result.Set(i+1,DynValue.NewTable(item));
        }
        return DynValue.NewTable(result);
    }

    private void ReplaceLocalAccessories(SceneNode node,Table instance,List<LocalAccessoryRow> rows,bool includeRigid)
    {
        if(!includeRigid)
        {
            var rigid=SnapshotLocalAccessories(node,false,true);
            if(rigid.Count+rows.Count>MaxDescriptionAccessories||rigid.Any(old=>rows.Any(row=>row.AssetId==old.AssetId)))
                throw new ScriptRuntimeException("Layered accessories conflict with existing rigid accessory metadata.");
        }
        var previous=node.Children.Where(c=>AssetAccessoryChild(c)&&(includeRigid||c.AvatarDescriptionPart!.IsLayered)).ToArray();
        var desired=new List<SceneNode>();var changed=new List<(SceneNode Node,string Property)>();var fresh=new List<SceneNode>();
        foreach(var row in rows.Where(row=>row.IsLayered))
        {
            var child=previous.FirstOrDefault(c=>c.AvatarDescriptionPart!.IsLayered&&c.AvatarDescriptionPart.AssetId==row.AssetId&&c.AvatarDescriptionPart.AccessoryType==row.AccessoryType);
            if(child is null)
            {
                child=new SceneNode{Type="AccessoryDescription",Name="AccessoryDescription",AvatarDescriptionPart=new AvatarDescriptionPartData
                    {AssetId=row.AssetId,AccessoryType=row.AccessoryType,IsLayered=true,Order=row.Order!.Value,Puffiness=row.Puffiness}};
                fresh.Add(child);
            }
            else
            {
                var data=child.AvatarDescriptionPart!;
                if(data.Order!=row.Order!.Value){data.Order=row.Order.Value;changed.Add((child,"Order"));}
                if(data.Puffiness!=row.Puffiness){data.Puffiness=row.Puffiness;changed.Add((child,"Puffiness"));}
            }
            desired.Add(child);
        }
        var description=node.HumanoidDescription??new();var csvChanges=new List<string>();
        if(includeRigid)
            foreach(var (type,property) in RigidAccessoryProperties)
            {
                string next=string.Join(",",rows.Where(r=>!r.IsLayered&&r.AccessoryType==type).Select(r=>r.AssetId.ToString(CultureInfo.InvariantCulture)));
                if(description.GetAccessory(property)!=next){description.AccessoryValues[property]=next;csvChanges.Add(property);}
            }
        node.HumanoidDescription=description;
        foreach(var removed in previous.Where(c=>!desired.Contains(c)))
            if(instances.ContainsKey(removed.Id)&&ReferenceEquals(FindParentNode(removed),node))
                DestroyInstance(removed,notifyParentChange:false,refreshParent:false);
        if(!IsLiveInstance(node,instance))return;
        foreach(var child in fresh)
        {
            createdNodes[child.Id]=child;instances[child.Id]=CreateInstance(child);
            instances[child.Id].Set("Parent",DynValue.NewTable(instance));
        }
        foreach(var child in desired.Where(c=>instances.ContainsKey(c.Id)))
        {
            if(!fresh.Contains(child)&&!ReferenceEquals(FindParentNode(child),node))continue;
            node.Children.Remove(child);node.Children.Add(child);
        }
        RefreshParentChildren(node);
        foreach(var child in fresh.Where(c=>instances.ContainsKey(c.Id)))
            NotifyPropertyChanged(child,"Parent",DynValue.NewTable(instance));
        foreach(var (child,property) in changed)
            if(instances.ContainsKey(child.Id))NotifyPropertyChanged(child,property,GetAvatarPartProperty(child,property));
        foreach(var property in csvChanges)
            if(IsLiveInstance(node,instance))NotifyPropertyChanged(node,property,GetHumanoidDescriptionProperty(node,property));
    }

    private void InstallHumanoidAccessoriesMetadata(SceneNode node,Table instance)
    {
        instance.Set("GetAccessories",DynValue.NewCallback((_,args)=>
        {
            int i=GetInstanceMethodArgumentIndex(node,args);
            if(!IsLiveInstance(node,instance)||args.Count!=i+1||args[i].Type!=DataType.Boolean)
                throw new ScriptRuntimeException("GetAccessories expects includeRigidAccessories.");
            SynchronizeInstances();
            if(!IsLiveInstance(node,instance))return DynValue.Nil;
            return LocalAccessoryRowsTable(SnapshotLocalAccessories(node,true,args[i].Boolean));
        }));
        instance.Set("SetAccessories",DynValue.NewCallback((_,args)=>
        {
            int i=GetInstanceMethodArgumentIndex(node,args);
            if(!IsLiveInstance(node,instance)||args.Count!=i+2||args[i+1].Type!=DataType.Boolean)
                throw new ScriptRuntimeException("SetAccessories expects an accessory array and includeRigidAccessories.");
            if(!changingDescriptionAccessories.Add(node.Id))throw new ScriptRuntimeException("Reentrant local accessory modification is not supported.");
            try
            {
                var rows=ReadLocalAccessoryRows(args[i],args[i+1].Boolean);
                SynchronizeInstances();
                if(IsLiveInstance(node,instance))ReplaceLocalAccessories(node,instance,rows,args[i+1].Boolean);
            }
            finally{changingDescriptionAccessories.Remove(node.Id);}
            return DynValue.Nil;
        }));
    }
}

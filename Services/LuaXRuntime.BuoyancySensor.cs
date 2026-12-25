using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private readonly HashSet<string> sensingBuoyancy = new(StringComparer.Ordinal);

    private static bool IsLocalBuoyancyProperty(SceneNode node,string name) =>
        node.Type == "BuoyancySensor" && name is "UpdateType" or "TouchingSurface" or "FullySubmerged";

    private DynValue ReadLocalBuoyancyProperty(SceneNode node,string name)
    {
        var data = node.BuoyancySensor ?? new BuoyancySensorData();
        return name switch
        {
            "UpdateType" => DynValue.NewString(data.UpdateType),
            "TouchingSurface" => DynValue.NewBoolean(data.TouchingSurface),
            "FullySubmerged" => DynValue.NewBoolean(data.FullySubmerged),
            _ => DynValue.Nil
        };
    }

    private DynValue GetLocalBuoyancyProperty(SceneNode node,string name)
    {
        if (name != "UpdateType") UpdateLocalBuoyancySensor(node);
        return ReadLocalBuoyancyProperty(node,name);
    }

    private void UpdateLocalBuoyancySensor(SceneNode node)
    {
        if (!instances.TryGetValue(node.Id,out var instance) || !IsLiveInstance(node,instance) ||
            !sensingBuoyancy.Add(node.Id)) return;
        try
        {
            var data = node.BuoyancySensor ??= new BuoyancySensorData();
            if (data.UpdateType != "OnRead") return;
            SynchronizeInstances();
            if (!IsLiveInstance(node,instance)) return;
            var (touching,fully) = MeasureLocalBuoyancy(node);
            ApplyLocalBuoyancyOutputs(node,data,touching,fully);
        }
        finally { sensingBuoyancy.Remove(node.Id); }
    }

    private (bool Touching,bool Fully) MeasureLocalBuoyancy(SceneNode sensor)
    {
        if (FindParentNode(sensor) is not { } part || !IsBasePart(part) || !IsAttached(part) ||
            part.Size.Length != 3 || !CollisionGeometry.TryPhysicalExtentsFrame(part,out var frame))
            return (false,false);
        var world=part;
        while(world is not null && world.Type is not ("Workspace" or "WorldModel"))world=FindParentNode(world);
        if(world?.Type!="Workspace" || project.Workspace.Children.FirstOrDefault(node=>node.Type=="Terrain") is not { } terrain)
            return (false,false);
        var size=CollisionGeometry.PhysicalExtentsSize(part);
        if(!IsFinite(size)||size.X<=0||size.Y<=0||size.Z<=0)return (false,false);
        var adjacentMin=new double[3];
        var adjacentMax=new double[3];
        var low=new int[3];
        var high=new int[3];
        for(var axis=0;axis<3;axis++)
        {
            var i=3+axis*3;
            double extent=(Math.Abs(frame[i])*size.X+Math.Abs(frame[i+1])*size.Y+Math.Abs(frame[i+2])*size.Z)*.5;
            double min=frame[axis]-extent, max=frame[axis]+extent;
            if(!double.IsFinite(min)||!double.IsFinite(max)||Math.Abs(min)>1_010_000||Math.Abs(max)>1_010_000)
                return (false,false);
            adjacentMin[axis]=min;adjacentMax[axis]=max;
            low[axis]=(int)Math.Floor((min+TerrainCellSize*.5)/TerrainCellSize);
            high[axis]=(int)Math.Ceiling((max+TerrainCellSize*.5)/TerrainCellSize)-1;
        }
        var required=(long)(high[0]-low[0]+1)*(high[1]-low[1]+1)*(high[2]-low[2]+1);
        var occupied=0;
        var touching=false;
        var above=false;
        foreach(var (coord,cell) in TerrainRegionCells(terrain,false))
        {
            if(cell.Material!="Water")continue;
            var coords=new[]{coord.X,coord.Y,coord.Z};
            var overlaps=true;
            var inside=true;
            for(var axis=0;axis<3;axis++)
            {
                double center=coords[axis]*TerrainCellSize, half=TerrainCellSize*.5;
                if(center+half<adjacentMin[axis]||center-half>adjacentMax[axis])overlaps=false;
                if(coords[axis]<low[axis]||coords[axis]>high[axis])inside=false;
            }
            touching|=overlaps;
            if(inside)occupied++;
            if(coord.Y==high[1]+1&&coord.X>=low[0]&&coord.X<=high[0]&&coord.Z>=low[2]&&coord.Z<=high[2])
                above=true;
        }
        return (touching,required>0&&required<=MaxTerrainCells&&occupied==required&&above);
    }

    private void ApplyLocalBuoyancyOutputs(SceneNode node,BuoyancySensorData data,bool touching,bool fully)
    {
        bool changedTouching=data.TouchingSurface!=touching,changedFully=data.FullySubmerged!=fully;
        data.TouchingSurface=touching;
        data.FullySubmerged=fully;
        node.BuoyancySensor=data;
        if(changedTouching)NotifyPropertyChanged(node,"TouchingSurface",DynValue.NewBoolean(touching));
        if(changedFully&&instances.ContainsKey(node.Id))NotifyPropertyChanged(node,"FullySubmerged",DynValue.NewBoolean(fully));
        if((changedTouching||changedFully)&&instances.ContainsKey(node.Id))FirePropertyChangedSignal(node,"OnSensorOutputChanged");
    }

    private DynValue SetLocalBuoyancyProperty(SceneNode node,string name,DynValue value)
    {
        if(!instances.ContainsKey(node.Id))return DynValue.Nil;
        var data=node.BuoyancySensor??=new BuoyancySensorData();
        if(name=="UpdateType")
        {
            if(value.Type!=DataType.String||!ControllerPartSensorData.UpdateTypes.Contains(value.String))
                throw new ScriptRuntimeException("Expected SensorUpdateType.");
            if(data.UpdateType!=value.String)
            {
                data.UpdateType=value.String;
                NotifyPropertyChanged(node,name,value);
            }
            return DynValue.Nil;
        }
        if(value.Type!=DataType.Boolean)throw new ScriptRuntimeException("Expected a sensor output boolean.");
        ApplyLocalBuoyancyOutputs(node,data,name=="TouchingSurface"?value.Boolean:data.TouchingSurface,
            name=="FullySubmerged"?value.Boolean:data.FullySubmerged);
        return DynValue.Nil;
    }

    private void InstallLocalBuoyancySensor(SceneNode node,Table instance)
    {
        node.BuoyancySensor?.Normalize();
        instance.Set("Sense",DynValue.NewCallback((_,args)=>
        {
            if(IsLiveInstance(node,instance)&&args.Count==GetInstanceMethodArgumentIndex(node,args))
                UpdateLocalBuoyancySensor(node);
            return DynValue.Nil;
        }));
        var signal=new Table(script);
        runtimeTypeTags.Add(signal,new LuaXTypeTag("RBXScriptSignal"));
        signal.Set("Connect",DynValue.NewCallback((_,args)=>
        {
            var i=GetServiceMethodArgumentIndex(signal,args);
            return args.Count==i+1&&args[i].Type==DataType.Function&&IsLiveInstance(node,instance)
                ? ConnectScriptCallback(propertyChangedSignalCallbacks,$"{node.Id}::property::OnSensorOutputChanged",args[i],"OnSensorOutputChanged")
                : DynValue.Nil;
        }));
        instance.Set("OnSensorOutputChanged",DynValue.NewTable(signal));
    }
}

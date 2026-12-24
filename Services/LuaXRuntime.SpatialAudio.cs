using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private void InstallLocalSpatialAudioEnums(Table enums)
    {
        foreach(var (name,values) in new[]{("EmitterPositionType",LocalSpatialAudioData.PositionTypes),("ListenerPositionType",LocalSpatialAudioData.PositionTypes),("DistanceAttenuationMode",LocalSpatialAudioData.DistanceModes),("AudioSimulationFidelity",LocalSpatialAudioData.Fidelities),("SimulationMode",LocalSpatialAudioData.SimulationModes)})
        {
            var table=new Table(script);
            foreach(var value in values)table.Set(value,DynValue.NewString(value));
            enums.Set(name,DynValue.NewTable(table));
        }
    }
    private static LocalSpatialAudioData SpatialData(SceneNode node) => node.LocalAudioGraph?.Spatial ?? new();
    private DynValue GetLocalSpatialAudioProperty(SceneNode node,string name)
    {
        var data=SpatialData(node);
        return name switch
        {
            "AcousticSimulationEnabled"=>DynValue.NewBoolean(data.AcousticSimulationEnabled),
            "AudioInteractionGroup"=>DynValue.NewString(data.AudioInteractionGroup),
            "PositionInstance"=>GetObjectValueReference(node.ObjectValueId),
            "DistanceAttenuationBounds"=>NumberRangeValue([..data.DistanceAttenuationBounds]),
            _=>data.GetEnum(name) is {} item?DynValue.NewString(item):DynValue.Nil
        };
    }
    private DynValue SetLocalSpatialAudioProperty(SceneNode node,string name,DynValue value)
    {
        var graph=node.LocalAudioGraph??new LocalAudioGraphData();var data=graph.Spatial??new LocalSpatialAudioData();
        switch(name)
        {
            case "AcousticSimulationEnabled" when value.Type==DataType.Boolean:
                if(data.AcousticSimulationEnabled==value.Boolean)return DynValue.Nil;data.AcousticSimulationEnabled=value.Boolean;break;
            case "AudioInteractionGroup" when value.Type==DataType.String:
                if(data.AudioInteractionGroup==value.String)return DynValue.Nil;data.AudioInteractionGroup=value.String;break;
            case "PositionInstance":
                var reference=value.IsNil()?null:ReadLiveInstance(value);
                if(!value.IsNil()&&reference is null)throw new ScriptRuntimeException("Expected live Instance or nil.");
                var id=reference?.Id??string.Empty;if(node.ObjectValueId==id)return DynValue.Nil;node.ObjectValueId=id;break;
            case "DistanceAttenuationBounds":
                if(!TryReadNumberRange(value,out var range))throw new ScriptRuntimeException("Expected NumberRange.");
                var old=data.DistanceAttenuationBounds;
                if(!data.TrySetBounds(range))throw new ScriptRuntimeException("Invalid distance bounds.");
                if(old.SequenceEqual(data.DistanceAttenuationBounds))return DynValue.Nil;break;
            default:
                if(value.Type!=DataType.String || data.GetEnum(name) is not {} before || !data.TrySetEnum(name,value.String))throw new ScriptRuntimeException("Invalid spatial audio property.");
                if(before==value.String)return DynValue.Nil;break;
        }
        graph.Spatial=data;node.LocalAudioGraph=graph;
        NotifyPropertyChanged(node,name,GetLocalSpatialAudioProperty(node,name));
        return DynValue.Nil;
    }
    private bool TrySpatialAudioFrame(SceneNode node,out float[] frame)
    {
        frame=[];
        var data=SpatialData(node);
        var target=data.PositionType=="Instance"?FindNode(node.ObjectValueId):FindParentNode(node);
        if(target is null||!instances.ContainsKey(target.Id))return false;
        if(SceneNodeTypes.IsAttachment(target))return TryGetAttachmentWorldFrame(target,out frame);
        if(SceneNodeTypes.IsModel(target))return SceneModelService.TryGetPivotFrame(target,out frame);
        if(IsBasePart(target)||target.Type=="Camera")return TryReadLiveAttachmentFrame(target,out frame);
        return false;
    }
    private void InstallLocalSpatialAudioMethods(SceneNode node,Table instance)
    {
        foreach(var method in LocalSpatialAudioData.Methods(node))
            instance.Set(method,DynValue.NewCallback((_,args)=>
            {
                if(!IsLiveInstance(node,instance))return DynValue.Nil;
                int index=GetInstanceMethodArgumentIndex(node,args);
                var graph=node.LocalAudioGraph??new LocalAudioGraphData();var data=graph.Spatial??new LocalSpatialAudioData();
                bool angle=method.Contains("Angle");
                if(method.StartsWith("Set",StringComparison.Ordinal))
                {
                    if(args.Count!=index+1)throw new ScriptRuntimeException("Expected attenuation dictionary or nil.");
                    var value=args[index];var curve=new SortedDictionary<double,double>();
                    if(!value.IsNil())
                    {
                        if(value.Type!=DataType.Table||runtimeTypeTags.TryGetValue(value.Table,out var typeTag))throw new ScriptRuntimeException("Expected attenuation dictionary.");
                        var pairs=value.Table.Pairs.Take(401).ToArray();
                        if(pairs.Length>400)throw new ScriptRuntimeException("Too many attenuation points.");
                        foreach(var pair in pairs)
                        {
                            if(pair.Key.Type!=DataType.Number||pair.Value.Type!=DataType.Number||!double.IsFinite(pair.Key.Number)||!double.IsFinite(pair.Value.Number)||pair.Key.Number<0||angle&&pair.Key.Number>180||pair.Value.Number<0||pair.Value.Number>1)
                                throw new ScriptRuntimeException("Invalid attenuation point.");
                            curve[pair.Key.Number]=pair.Value.Number;
                        }
                    }
                    if(angle)data.Angle=curve;else data.Distance=curve;
                    graph.Spatial=data;node.LocalAudioGraph=graph;return DynValue.Nil;
                }
                if(method is "GetAngleAttenuation" or "GetDistanceAttenuation")
                {
                    var table=new Table(script);
                    foreach(var (x,y) in angle?data.Angle:data.Distance)table.Set(DynValue.NewNumber(x),DynValue.NewNumber(y));
                    return DynValue.NewTable(table);
                }
                if(method=="GetWorldCFrame")return TrySpatialAudioFrame(node,out var frame)?MakeCFrame(frame):DynValue.Nil;
                string opposite=node.Type=="AudioEmitter"?"AudioListener":"AudioEmitter";
                if(method.StartsWith("GetInteracting",StringComparison.Ordinal))
                {
                    var table=new Table(script);int i=1;
                    if(TrySpatialAudioFrame(node,out var frameUnused))
                        foreach(var item in KnownNodes().Where(item=>item.Type==opposite&&instances.ContainsKey(item.Id)&&SpatialData(item).AudioInteractionGroup==data.AudioInteractionGroup))
                            if(TrySpatialAudioFrame(item,out var otherFrame))table.Set(i++,DynValue.NewTable(instances[item.Id]));
                    return DynValue.NewTable(table);
                }
                if(args.Count!=index+1||ReadLiveInstance(args[index]) is not {} other||other.Type!=opposite)throw new ScriptRuntimeException("Expected matching spatial audio instance.");
                if(!TrySpatialAudioFrame(node,out var a)||!TrySpatialAudioFrame(other,out var b))return DynValue.NewNumber(0);
                return DynValue.NewNumber(node.Type=="AudioEmitter"?LocalSpatialAudioMath.Compute(data,a,SpatialData(other),b):LocalSpatialAudioMath.Compute(SpatialData(other),b,data,a));
            }));
    }
}

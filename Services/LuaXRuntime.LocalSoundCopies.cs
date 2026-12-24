using System.Numerics;
using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed record LocalSoundCopyRequest(SceneNode Sound,SceneNode? SoundGroup,Vector3? Position);

public sealed partial class LuaXRuntime
{
    private const int LocalSoundCopyLimit=32;
    private static readonly HashSet<string> LocalCopyEffectTypes=new(StringComparer.Ordinal)
    {
        "PitchShiftSoundEffect","DistortionSoundEffect","EqualizerSoundEffect","ChorusSoundEffect",
        "CompressorSoundEffect","EchoSoundEffect","FlangeSoundEffect","TremoloSoundEffect","ReverbSoundEffect"
    };
    private readonly List<LocalSoundCopyRequest> localSoundCopies=[];

    public IReadOnlyList<LocalSoundCopyRequest> GetLocalSoundCopies()
    {
        localSoundCopies.RemoveAll(item=>!item.Sound.Playing);
        return localSoundCopies.ToArray();
    }

    private void ClearLocalSoundCopies()=>localSoundCopies.Clear();

    private void InstallLocalSoundCopyMethod(SceneNode node,Table instance)
    {
        instance.Set("PlayLocalSound",DynValue.NewCallback((_,args)=>
        {
            var index=SearchArgumentIndex(instance,args);
            if(!IsLiveInstance(node,instance) || currentGameScript is not { } owner ||
                !IsTaskOwnerActive(owner) || !IsClientScriptContext(FindScriptNode(owner.Id)))
                throw new ScriptRuntimeException("PlayLocalSound requires a live local client script.");
            if(args.Count!=index+1 || ReadLiveInstance(args[index]) is not { Type:"Sound" } source)
                throw new ScriptRuntimeException("PlayLocalSound expects one live Sound.");
            SynchronizeInstances();
            if(!IsLiveInstance(source,args[index].Table))
                throw new ScriptRuntimeException("Sound is no longer live.");
            localSoundCopies.RemoveAll(item=>!item.Sound.Playing);
            if(localSoundCopies.Count>=LocalSoundCopyLimit)
                throw new ScriptRuntimeException("Local sound copy limit reached.");
            var sound=new SceneNode
            {
                Type="Sound",Name=source.Name,Asset=source.Asset,
                Volume=source.Volume,PlaybackSpeed=source.PlaybackSpeed,
                SoundTimePosition=source.SoundTimePosition,Playing=true,Looped=false,
                SoundGroupId=source.SoundGroupId,RollOffMinDistance=source.RollOffMinDistance,
                RollOffMaxDistance=source.RollOffMaxDistance,RollOffMode=source.RollOffMode,
                Children=CopyLocalSoundEffects(source)
            };
            SceneNode? group=null;
            if(FindNode(source.SoundGroupId) is { Type:"SoundGroup" } originalGroup && IsAttached(originalGroup))
                group=new SceneNode
                {
                    Type="SoundGroup",Name=originalGroup.Name,SoundGroupVolume=originalGroup.SoundGroupVolume,
                    Children=CopyLocalSoundEffects(originalGroup)
                };
            var position=LocalSoundCopyPosition(source);
            localSoundCopies.Add(new(sound,group,position));
            return DynValue.Nil;
        }));
    }

    private Vector3? LocalSoundCopyPosition(SceneNode source)
    {
        if(FindParentNode(source) is not { } parent ||
            !GameProjectStore.Flatten(project.Workspace.Children).Any(item=>ReferenceEquals(item,parent))) return null;
        if(SceneNodeTypes.IsBasePart(parent) && ValidLocalSoundPosition(parent.Position))
            return new Vector3(parent.Position[0],parent.Position[1],parent.Position[2]);
        if(SceneNodeTypes.IsAttachment(parent) && TryGetAttachmentWorldFrame(parent,out var frame) && ValidLocalSoundPosition(frame))
            return new Vector3(frame[0],frame[1],frame[2]);
        return null;
    }

    private static List<SceneNode> CopyLocalSoundEffects(SceneNode source)
    {
        var effects=source.Children.Where(child=>LocalCopyEffectTypes.Contains(child.Type)).Take(33).ToArray();
        if(effects.Length>32) throw new ScriptRuntimeException("Too many local sound effects to copy.");
        return effects.Select(effect=>new SceneNode
        {
            Type=effect.Type,Name=effect.Name,Enabled=effect.Enabled,
            PitchShiftOctave=effect.PitchShiftOctave,DistortionLevel=effect.DistortionLevel,
            EqualizerLowGain=effect.EqualizerLowGain,EqualizerMidGain=effect.EqualizerMidGain,EqualizerHighGain=effect.EqualizerHighGain,
            ChorusDepth=effect.ChorusDepth,ChorusMix=effect.ChorusMix,ChorusRate=effect.ChorusRate,
            CompressorAttack=effect.CompressorAttack,CompressorGainMakeup=effect.CompressorGainMakeup,
            CompressorRatio=effect.CompressorRatio,CompressorRelease=effect.CompressorRelease,
            CompressorThreshold=effect.CompressorThreshold,CompressorSideChainId=effect.CompressorSideChainId,
            EchoDelay=effect.EchoDelay,EchoFeedback=effect.EchoFeedback,EchoDryLevel=effect.EchoDryLevel,EchoWetLevel=effect.EchoWetLevel,
            FlangeDepth=effect.FlangeDepth,FlangeMix=effect.FlangeMix,FlangeRate=effect.FlangeRate,
            TremoloDepth=effect.TremoloDepth,TremoloDuty=effect.TremoloDuty,TremoloFrequency=effect.TremoloFrequency,
            ReverbDecayTime=effect.ReverbDecayTime,ReverbDensity=effect.ReverbDensity,ReverbDiffusion=effect.ReverbDiffusion,
            ReverbDryLevel=effect.ReverbDryLevel,ReverbWetLevel=effect.ReverbWetLevel
        }).ToList();
    }
}

using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private const int LocalPhysicsSamples = 16;
    private readonly Queue<double> localPhysicsFrameIntervals = new();
    private PhysicsSimulationService? localPhysicsFrameSource;
    private long localObservedPhysicsFrame;
    private int localPhysicsActivePartCount;
    private int localPhysicsTimePercent;

    private void ClearLocalPhysicsFrameSamples()
    {
        localObservedPhysicsStepCost=0;
        localPhysicsFrameIntervals.Clear();
        localPhysicsActivePartCount=0;
        localPhysicsTimePercent=0;
    }

    public void ObserveLocalPhysicsFrame(PhysicsSimulationService source, double wallElapsedSeconds)
    {
        if (!source.TracksProject(project) || source.CompletedFrameCount <= 0) return;
        var count = source.CompletedFrameCount;
        if (ReferenceEquals(source,localPhysicsFrameSource))
        {
            if (count <= localObservedPhysicsFrame) return;
            if (count != localObservedPhysicsFrame+1) ClearLocalPhysicsFrameSamples();
        }
        else ClearLocalPhysicsFrameSamples();

        localPhysicsFrameSource=source;
        localObservedPhysicsFrame=count;
        if (simulationPaused)
        {
            ClearLocalPhysicsFrameSamples();
            return;
        }
        localObservedPhysicsStepCost=source.LastCompletedStepCostSeconds;
        localPhysicsActivePartCount=source.LastCompletedActivePartCount;
        if (wallElapsedSeconds<=0 || !double.IsFinite(wallElapsedSeconds) || !double.IsFinite(1/wallElapsedSeconds))
        {
            localPhysicsFrameIntervals.Clear();
            localPhysicsTimePercent=0;
            return;
        }
        localPhysicsTimePercent = (int)Math.Round(Math.Clamp(source.LastCompletedSimulatedSeconds / wallElapsedSeconds,0,1)*100,MidpointRounding.AwayFromZero);
        localPhysicsFrameIntervals.Enqueue(wallElapsedSeconds);
        while(localPhysicsFrameIntervals.Count>LocalPhysicsSamples) localPhysicsFrameIntervals.Dequeue();
    }

    private void InstallLocalPhysicsFps(SceneNode node,Table instance)
    {
        instance.Set("GetNumAwakeParts",DynValue.NewCallback((_,args)=>
        {
            if(!IsLiveInstance(node,instance) || args.Count!=SearchArgumentIndex(instance,args))
                throw new ScriptRuntimeException("GetNumAwakeParts expects no arguments on a live Workspace.");
            return DynValue.NewNumber(simulationPaused?0:localPhysicsActivePartCount);
        }));
        instance.Set("GetPhysicsThrottling",DynValue.NewCallback((_,args)=>
        {
            if(!IsLiveInstance(node,instance)||args.Count!=SearchArgumentIndex(instance,args))
                throw new ScriptRuntimeException("GetPhysicsThrottling expects no arguments on a live Workspace.");
            return DynValue.NewNumber(simulationPaused?0:localPhysicsTimePercent);
        }));
        instance.Set("GetRealPhysicsFPS",DynValue.NewCallback((_,args)=>
        {
            if(!IsLiveInstance(node,instance) || args.Count!=SearchArgumentIndex(instance,args))
                throw new ScriptRuntimeException("GetRealPhysicsFPS expects no arguments on a live Workspace.");
            var duration=localPhysicsFrameIntervals.Sum();
            var fps=duration>0 && double.IsFinite(duration) ? localPhysicsFrameIntervals.Count/duration:0;
            return DynValue.NewNumber(!simulationPaused && double.IsFinite(fps) ? fps:0);
        }));
    }
}

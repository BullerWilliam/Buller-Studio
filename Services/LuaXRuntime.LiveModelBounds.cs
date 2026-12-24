using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private void InstallLocalLiveModelBounds(SceneNode model,Table instance)
    {
        DynValue GetBounds(CallbackArguments args,bool sizeOnly)
        {
            if(!IsLiveInstance(model,instance)||args.Count!=GetInstanceMethodArgumentIndex(model,args))
                throw new ScriptRuntimeException("Model bounds methods require a live Model and take no arguments.");
            SynchronizeInstances();
            if(!IsLiveInstance(model,instance))throw new ScriptRuntimeException("The Model is no longer live.");
            if(!SceneModelService.TryGetBoundingBox(model,out var frame,out var size))return DynValue.Nil;
            return sizeOnly?VectorValue(size):DynValue.NewTuple(MakeCFrame(frame),VectorValue(size));
        }
        instance.Set("GetExtentsSize",DynValue.NewCallback((_,args)=>GetBounds(args,true)));
        instance.Set("GetBoundingBox",DynValue.NewCallback((_,args)=>GetBounds(args,false)));
    }
}

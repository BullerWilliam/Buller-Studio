using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private static DynValue GetLocalMotorProperty(SceneNode node,string property)=>DynValue.NewNumber(LocalMotorData.Read(node,property));
    private DynValue SetLocalMotorProperty(SceneNode node,string property,DynValue value)
    {
        if(!instances.TryGetValue(node.Id,out var instance)||!IsLiveInstance(node,instance))
            throw new ScriptRuntimeException("The motor is no longer live.");
        if(value.Type!=DataType.Number||!LocalMotorData.Valid(property,value.Number))
            throw new ScriptRuntimeException("Expected a finite motor value in local bounds (velocity must be nonnegative).");
        var number=(float)value.Number;
        if(LocalMotorData.Read(node,property)==number)return DynValue.Nil;
        LocalMotorData.Store(node,property,number);
        NotifyPropertyChanged(node,property,DynValue.NewNumber(number));
        return DynValue.Nil;
    }
}

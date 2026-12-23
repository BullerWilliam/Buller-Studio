using System.Runtime.CompilerServices;
using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private sealed class ValueCurveBox(ValueCurveKeyData key) { public ValueCurveKeyData Key = key; }
    private readonly ConditionalWeakTable<Table, ValueCurveBox> valueCurveBoxes = new();

    private bool ReadValueCurveValue(DynValue value, out ValueCurveStoredValue result)
    {
        result = value.Type switch
        {
            DataType.Number => new("Number", Number: value.Number),
            DataType.Boolean => new("Boolean", Boolean: value.Boolean),
            DataType.String => new("String", Text: value.String),
            _ => new("Nil")
        };
        if (TryReadVector3(value, out var vector)) result = new("Vector3", X: vector.X, Y: vector.Y, Z: vector.Z);
        else if (TryReadVector2(value, out var pair)) result = new("Vector2", X: pair[0], Y: pair[1]);
        else if (TryReadContrastColor(value, out var color)) result = new("Color3", X: color[0], Y: color[1], Z: color[2]);
        return ValueCurveData.IsValidValue(result);
    }

    private DynValue MakeValueCurveValue(ValueCurveStoredValue value) => value.Type switch
    {
        "Number" => DynValue.NewNumber(value.Number),
        "Boolean" => DynValue.NewBoolean(value.Boolean),
        "String" => DynValue.NewString(value.Text),
        "Vector3" => VectorValue([value.X,value.Y,value.Z]),
        "Vector2" => Vector2Value([value.X,value.Y]),
        "Color3" => CreateColor(value.X,value.Y,value.Z),
        _ => DynValue.Nil
    };

    private bool ReadNewValueCurveKey(CallbackArguments args, int index, out ValueCurveKeyData key)
    {
        key = new(0,new("Nil"),CurveInterpolation.Constant);
        if (args.Count < index+2 || args.Count > index+3 || !TryFiniteCurveNumber(args[index], out var time) || !ReadValueCurveValue(args[index+1], out var value)) return false;
        var mode = CurveInterpolation.Constant;
        if (args.Count == index+3 && !TryCurveInterpolation(args[index+2],out mode)) return false;
        key = ValueCurveData.NormalizeKey(new(time,value,mode));
        return ValueCurveData.IsValid(key);
    }

    private void InstallValueCurveTypes()
    {
        var factory = new Table(script);
        factory.Set("new", DynValue.NewCallback((_, args) =>
        {
            if (!ReadNewValueCurveKey(args,0,out var key)) throw new ScriptRuntimeException("ValueCurveKey needs a finite time, supported value and compatible interpolation mode.");
            return MakeValueCurveKey(key);
        }));
        script.Globals.Set("ValueCurveKey",DynValue.NewTable(factory));
    }

    private DynValue MakeValueCurveKey(ValueCurveKeyData value)
    {
        var table = new Table(script);
        var box = new ValueCurveBox(value);
        valueCurveBoxes.Add(table,box);
        runtimeTypeTags.Add(table,new LuaXTypeTag("ValueCurveKey"));
        var meta = new Table(script);
        meta.Set("__index",DynValue.NewCallback((_,args) => args.Count == 2 && args[1].Type == DataType.String ? args[1].String switch
        {
            "Time" => DynValue.NewNumber(box.Key.Time),
            "Value" => MakeValueCurveValue(box.Key.Value),
            "Interpolation" => DynValue.NewTable(curveInterpolationItems[box.Key.Interpolation]),
            "LeftTangent" => box.Key.LeftTangent is double l ? DynValue.NewNumber(l) : DynValue.Nil,
            "RightTangent" => box.Key.RightTangent is double r ? DynValue.NewNumber(r) : DynValue.Nil,
            _ => DynValue.Nil
        } : DynValue.Nil));
        meta.Set("__newindex",DynValue.NewCallback((_,args) =>
        {
            if (args.Count != 3 || args[1].Type != DataType.String) return DynValue.Nil;
            var key = box.Key;
            var field = args[1].String;
            var next = args[2];
            if (field == "Value")
            {
                if (!ReadValueCurveValue(next,out var data)) throw new ScriptRuntimeException("Unsupported ValueCurveKey value.");
                key = key with { Value = data };
            }
            else if (field == "Interpolation")
            {
                if (!TryCurveInterpolation(next,out var interpolation)) throw new ScriptRuntimeException("Expected KeyInterpolationMode.");
                key = key with { Interpolation = interpolation };
            }
            else if (field == "Time")
            {
                if (!TryFiniteCurveNumber(next,out var time)) throw new ScriptRuntimeException("Time must be finite.");
                key = key with { Time = time };
            }
            else if (field is "LeftTangent" or "RightTangent")
            {
                if (field == "RightTangent" && key.Interpolation != CurveInterpolation.Cubic) throw new ScriptRuntimeException("RightTangent requires Cubic.");
                if (!next.IsNil() && (next.Type != DataType.Number || !double.IsFinite(next.Number))) throw new ScriptRuntimeException("Tangent must be finite or nil.");
                double? tangent = next.IsNil() ? null : next.Number;
                key = field == "LeftTangent" ? key with { LeftTangent = tangent } : key with { RightTangent = tangent };
            }
            else throw new ScriptRuntimeException("Unknown ValueCurveKey property.");
            key = ValueCurveData.NormalizeKey(key);
            if (!ValueCurveData.IsValid(key)) throw new ScriptRuntimeException("Unsupported ValueCurveKey interpolation for this value type.");
            box.Key = key;
            return DynValue.Nil;
        }));
        table.MetaTable = meta;
        return DynValue.NewTable(table);
    }

    private bool ReadValueCurveKey(DynValue value,out ValueCurveKeyData key)
    {
        if (value.Type == DataType.Table && valueCurveBoxes.TryGetValue(value.Table,out var box)) { key = box.Key; return true; }
        key = new(0,new("Nil"),CurveInterpolation.Constant);
        return false;
    }

    private static DynValue GetValueCurveProperty(SceneNode node,string name) => name == "Length"
        ? DynValue.NewNumber(node.ValueCurveKeys?.Count ?? 0)
        : DynValue.NewString(ValueCurveData.ValueType(node.ValueCurveKeys ?? []));

    private void InstallValueCurve(SceneNode node,Table instance)
    {
        DynValue Pair(DynValue left,DynValue right)
        {
            var result = new Table(script); result.Set(1,left); result.Set(2,right); return DynValue.NewTable(result);
        }
        void Changed(int oldCount,string oldType)
        {
            var keys = node.ValueCurveKeys ?? [];
            if (oldCount != keys.Count) NotifyPropertyChanged(node,"Length",DynValue.NewNumber(keys.Count));
            var type = ValueCurveData.ValueType(keys);
            if (oldType != type) NotifyPropertyChanged(node,"ValueType",DynValue.NewString(type));
        }
        DynValue Insert(ValueCurveKeyData key)
        {
            var keys = node.ValueCurveKeys ??= [];
            var oldType = ValueCurveData.ValueType(keys);
            if (keys.Count > 0 && key.Value.Type != oldType) return Pair(DynValue.False,DynValue.NewNumber(-1));
            var oldCount = keys.Count;
            var position = ValueCurveData.LowerBound(keys,key.Time);
            var added = position == oldCount || keys[position].Time != key.Time;
            if (added && oldCount >= ValueCurveData.MaximumKeys) return Pair(DynValue.False,DynValue.NewNumber(-1));
            if (added) keys.Insert(position,key); else keys[position] = key;
            Changed(oldCount,oldType);
            return Pair(DynValue.NewBoolean(added),DynValue.NewNumber(position+1));
        }
        instance.Set("GetKeys",DynValue.NewCallback((_,args) =>
        {
            if (!IsLiveInstance(node,instance)) return DynValue.Nil;
            var result = new Table(script);
            var keys = node.ValueCurveKeys ?? [];
            for (var i = 0;i<keys.Count;i++) result.Set(i+1,MakeValueCurveKey(keys[i]));
            return DynValue.NewTable(result);
        }));
        instance.Set("GetKeyAtIndex",DynValue.NewCallback((_,args) =>
        {
            var index = SearchArgumentIndex(instance,args);
            var position = args.Count == index+1 ? ReadCurveIndex(args[index]) : 0;
            var keys = node.ValueCurveKeys ?? [];
            return IsLiveInstance(node,instance) && position>=1 && position<=keys.Count ? MakeValueCurveKey(keys[position-1]) : DynValue.Nil;
        }));
        instance.Set("GetKeyIndicesAtTime",DynValue.NewCallback((_,args) =>
        {
            var index = SearchArgumentIndex(instance,args);
            if (!IsLiveInstance(node,instance) || args.Count != index+1 || args[index].Type != DataType.Number || !double.IsFinite(args[index].Number)) return DynValue.Nil;
            var (before,after) = ValueCurveData.Bracket(node.ValueCurveKeys ?? [], args[index].Number);
            return Pair(DynValue.NewNumber(before),DynValue.NewNumber(after));
        }));
        instance.Set("GetValueAtTime",DynValue.NewCallback((_,args) =>
        {
            var index = SearchArgumentIndex(instance,args);
            return IsLiveInstance(node,instance) && args.Count == index+1 && args[index].Type == DataType.Number &&
                ValueCurveData.Sample(node.ValueCurveKeys ?? [],args[index].Number) is { } value ? MakeValueCurveValue(value) : DynValue.Nil;
        }));
        instance.Set("InsertKey",DynValue.NewCallback((_,args) =>
        {
            var index = SearchArgumentIndex(instance,args);
            if (!IsLiveInstance(node,instance)) return DynValue.Nil;
            if (args.Count != index+1 || !ReadValueCurveKey(args[index],out var key)) throw new ScriptRuntimeException("InsertKey expects ValueCurveKey.");
            return Insert(key);
        }));
        instance.Set("InsertKeyValue",DynValue.NewCallback((_,args) =>
        {
            var index = SearchArgumentIndex(instance,args);
            if (!IsLiveInstance(node,instance)) return DynValue.Nil;
            if (!ReadNewValueCurveKey(args,index,out var key)) throw new ScriptRuntimeException("Invalid ValueCurve key.");
            return Insert(key);
        }));
        instance.Set("RemoveKeyAtIndex",DynValue.NewCallback((_,args) =>
        {
            var index = SearchArgumentIndex(instance,args);
            var keys = node.ValueCurveKeys ?? [];
            if (!IsLiveInstance(node,instance) || args.Count < index+1 || args.Count > index+2) return DynValue.NewNumber(0);
            var start = ReadCurveIndex(args[index]);
            var count = args.Count == index+2 ? ReadCurveIndex(args[index+1]) : 1;
            if (start<1 || start>keys.Count || count<1) return DynValue.NewNumber(0);
            var oldCount = keys.Count;
            var oldType = ValueCurveData.ValueType(keys);
            var removal = Math.Min(count,keys.Count-start+1);
            keys.RemoveRange(start-1,removal);
            Changed(oldCount,oldType);
            return DynValue.NewNumber(removal);
        }));
        instance.Set("SetKeys",DynValue.NewCallback((_,args) =>
        {
            var index = SearchArgumentIndex(instance,args);
            if (!IsLiveInstance(node,instance)) return DynValue.Nil;
            if (args.Count != index+1 || args[index].Type != DataType.Table || args[index].Table.Length > ValueCurveData.MaximumKeys)
                throw new ScriptRuntimeException("SetKeys expects a bounded array of ValueCurveKeys.");
            var array = args[index].Table;
            if (array.Pairs.Any(pair => pair.Key.Type != DataType.Number || pair.Key.Number<1 || pair.Key.Number>array.Length || Math.Truncate(pair.Key.Number)!=pair.Key.Number))
                throw new ScriptRuntimeException("SetKeys expects a dense array.");
            var input = new List<ValueCurveKeyData>(array.Length);
            for (var i=1;i<=array.Length;i++)
            {
                if (!ReadValueCurveKey(array.Get(i),out var key)) throw new ScriptRuntimeException("SetKeys expects ValueCurveKeys.");
                input.Add(key);
            }
            var oldKeys = node.ValueCurveKeys ?? [];
            var oldType = ValueCurveData.ValueType(oldKeys);
            if (input.Count > 0 && (input.Any(key=>key.Value.Type!=input[0].Value.Type) || oldKeys.Count>0 && input[0].Value.Type!=oldType)) return DynValue.NewNumber(0);
            node.ValueCurveKeys = ValueCurveData.Normalize(input);
            Changed(oldKeys.Count,oldType);
            return DynValue.NewNumber(node.ValueCurveKeys.Count);
        }));
    }
}

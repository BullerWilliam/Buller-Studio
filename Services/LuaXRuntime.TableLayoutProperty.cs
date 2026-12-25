using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private static bool IsLocalTableLayoutProperty(SceneNode node,string name) =>
        node.Type=="UITableLayout" && name.ToLowerInvariant() is "tablecolumns" or "layoutspacing" or "padding" or "majoraxis";

    private DynValue GetLocalTableLayoutProperty(SceneNode node,string name) => name.ToLowerInvariant() switch
    {
        "tablecolumns" => DynValue.NewNumber(node.TableColumns),
        "layoutspacing" => DynValue.NewNumber(node.LayoutSpacing),
        "padding" => CreateUDim2Value(node.TablePaddingScale,node.TablePadding),
        "majoraxis" => DynValue.NewString(node.TableMajorAxis),
        _ => DynValue.Nil
    };

    private DynValue SetLocalTableLayoutProperty(SceneNode node,string name,DynValue value)
    {
        if(!instances.TryGetValue(node.Id,out var instance)||!IsLiveInstance(node,instance))
            throw new ScriptRuntimeException("UITableLayout is not live.");
        string canonical;
        switch(name.ToLowerInvariant())
        {
            case "tablecolumns":
                if(value.Type!=DataType.Number||!double.IsFinite(value.Number))throw new ScriptRuntimeException("TableColumns requires a finite number.");
                var columns=(int)Math.Clamp(value.Number,1,24);
                if(node.TableColumns==columns)return DynValue.Nil;
                node.TableColumns=columns;canonical="TableColumns";break;
            case "layoutspacing":
                if(value.Type!=DataType.Number||!double.IsFinite(value.Number))throw new ScriptRuntimeException("LayoutSpacing requires a finite number.");
                var spacing=(float)Math.Clamp(value.Number,0,1000000);
                if(node.LayoutSpacing==spacing)return DynValue.Nil;
                node.LayoutSpacing=spacing;canonical="LayoutSpacing";break;
            case "padding":
                if(!TryReadUDim2(value,out var scale,out var offset)||scale.Any(x=>!float.IsFinite(x))||offset.Any(x=>!float.IsFinite(x)))
                    throw new ScriptRuntimeException("Padding requires a finite UDim2.");
                if(node.TablePaddingScale.SequenceEqual(scale)&&node.TablePadding.SequenceEqual(offset))return DynValue.Nil;
                node.TablePaddingScale=scale;node.TablePadding=offset;canonical="Padding";break;
            case "majoraxis":
                if(value.Type!=DataType.String||value.String is not ("RowMajor" or "ColumnMajor"))throw new ScriptRuntimeException("MajorAxis requires a valid TableMajorAxis.");
                if(node.TableMajorAxis==value.String)return DynValue.Nil;
                node.TableMajorAxis=value.String;canonical="MajorAxis";break;
            default: throw new ScriptRuntimeException("Invalid UITableLayout property.");
        }
        NotifyPropertyChanged(node,canonical,GetLocalTableLayoutProperty(node,canonical));return DynValue.Nil;
    }

    private static bool IsLocalAnimationIdProperty(SceneNode node,string name) =>
        node.Type=="Animation" && name.Equals("AnimationId",StringComparison.OrdinalIgnoreCase);

    private DynValue SetLocalAnimationId(SceneNode node,DynValue value)
    {
        if(!instances.TryGetValue(node.Id,out var instance)||!IsLiveInstance(node,instance))throw new ScriptRuntimeException("Animation is not live.");
        if(value.Type!=DataType.String)throw new ScriptRuntimeException("AnimationId requires a string.");
        if(node.AnimationId==value.String)return DynValue.Nil;
        node.AnimationId=value.String;NotifyPropertyChanged(node,"AnimationId",DynValue.NewString(node.AnimationId));return DynValue.Nil;
    }
}

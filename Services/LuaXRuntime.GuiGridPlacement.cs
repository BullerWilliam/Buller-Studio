using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private static string? GridPlacementMember(SceneNode node,string name)=>node.Type=="UIGridLayout"?name.ToLowerInvariant() switch
    {
        "startcorner"=>"StartCorner",
        "horizontalalignment"=>"HorizontalAlignment",
        "verticalalignment"=>"VerticalAlignment",
        "sortorder"=>"SortOrder",
        "cellsize"=>"CellSize",
        "cellpadding"=>"CellPadding",
        "filldirection"=>"FillDirection",
        "filldirectionmaxcells"=>"FillDirectionMaxCells",
        _=>null
    }:null;

    private DynValue GetGridPlacement(SceneNode node,string property)=>property switch
    {
        "StartCorner"=>DynValue.NewString(node.GridStartCorner),
        "HorizontalAlignment"=>DynValue.NewString(node.HorizontalAlignment),
        "VerticalAlignment"=>DynValue.NewString(node.VerticalAlignment),
        "CellSize"=>CreateUDim2Value(node.CellSizeScale,node.CellSize),
        "CellPadding"=>CreateUDim2Value(node.CellPaddingScale,node.CellPadding),
        "FillDirection"=>DynValue.NewString(node.FillDirection),
        "FillDirectionMaxCells"=>DynValue.NewNumber(node.FillDirectionMaxCells),
        _=>DynValue.NewString(node.SortOrder)
    };

    private DynValue SetGridPlacement(SceneNode node,string property,DynValue value)
    {
        if(!instances.TryGetValue(node.Id,out var instance)||!IsLiveInstance(node,instance))throw new ScriptRuntimeException("Grid layout is no longer live.");
        if(property is "CellSize" or "CellPadding")
        {
            if(!IsTypedValue(value,"UDim2")||!TryReadUDim2(value,out var scale,out var offset))throw new ScriptRuntimeException($"Invalid {property}.");
            if(property=="CellSize")
            {
                if(node.CellSizeScale.SequenceEqual(scale)&&node.CellSize.SequenceEqual(offset))return DynValue.Nil;
                node.CellSizeScale=scale;node.CellSize=offset;
            }
            else
            {
                if(node.CellPaddingScale.SequenceEqual(scale)&&node.CellPadding.SequenceEqual(offset))return DynValue.Nil;
                node.CellPaddingScale=scale;node.CellPadding=offset;
            }
            NotifyPropertyChanged(node,property,GetGridPlacement(node,property));return DynValue.Nil;
        }
        if(property=="FillDirectionMaxCells")
        {
            if(value.Type!=DataType.Number||!double.IsFinite(value.Number)||value.Number!=Math.Truncate(value.Number))throw new ScriptRuntimeException("FillDirectionMaxCells expects an integer.");
            var next=(int)Math.Clamp(value.Number,0,1000);
            if(node.FillDirectionMaxCells==next)return DynValue.Nil;
            node.FillDirectionMaxCells=next;NotifyPropertyChanged(node,property,DynValue.NewNumber(next));return DynValue.Nil;
        }
        if(value.Type!=DataType.String)throw new ScriptRuntimeException($"Invalid {property}.");
        var valid=property switch
        {
            "StartCorner"=>value.String is "TopLeft" or "TopRight" or "BottomLeft" or "BottomRight",
            "HorizontalAlignment"=>value.String is "Left" or "Right" or "Center",
            "VerticalAlignment"=>value.String is "Top" or "Bottom" or "Center",
            "FillDirection"=>value.String is "Horizontal" or "Vertical",
            _=>value.String is "LayoutOrder" or "Name"
        };
        if(!valid)throw new ScriptRuntimeException($"Invalid {property}.");
        if(GetGridPlacement(node,property).String==value.String)return DynValue.Nil;
        switch(property)
        {
            case "StartCorner":node.GridStartCorner=value.String;break;
            case "HorizontalAlignment":node.HorizontalAlignment=value.String;break;
            case "VerticalAlignment":node.VerticalAlignment=value.String;break;
            case "FillDirection":node.FillDirection=value.String;break;
            default:node.SortOrder=value.String;break;
        }
        NotifyPropertyChanged(node,property,value);
        return DynValue.Nil;
    }

    private void InstallGridPlacementEnums(Table enums)
    {
        void Define(string name,params string[] items)
        {
            var table=new Table(script);
            foreach(var item in items)table.Set(item,DynValue.NewString(item));
            table.ReadOnly=true;
            enums.Set(name,DynValue.NewTable(table));
        }
        Define("StartCorner","TopLeft","TopRight","BottomLeft","BottomRight");
        Define("HorizontalAlignment","Left","Center","Right");
        Define("VerticalAlignment","Top","Center","Bottom");
        Define("SortOrder","Name","LayoutOrder");
    }
}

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
        _=>null
    }:null;

    private DynValue GetGridPlacement(SceneNode node,string property)=>DynValue.NewString(property switch
    {
        "StartCorner"=>node.GridStartCorner,
        "HorizontalAlignment"=>node.HorizontalAlignment,
        "VerticalAlignment"=>node.VerticalAlignment,
        _=>node.SortOrder
    });

    private DynValue SetGridPlacement(SceneNode node,string property,DynValue value)
    {
        if(!instances.ContainsKey(node.Id))throw new ScriptRuntimeException("Grid layout is no longer live.");
        if(value.Type!=DataType.String)throw new ScriptRuntimeException($"Invalid {property}.");
        var valid=property switch
        {
            "StartCorner"=>value.String is "TopLeft" or "TopRight" or "BottomLeft" or "BottomRight",
            "HorizontalAlignment"=>value.String is "Left" or "Right" or "Center",
            "VerticalAlignment"=>value.String is "Top" or "Bottom" or "Center",
            _=>value.String is "LayoutOrder" or "Name"
        };
        if(!valid)throw new ScriptRuntimeException($"Invalid {property}.");
        if(GetGridPlacement(node,property).String==value.String)return DynValue.Nil;
        switch(property)
        {
            case "StartCorner":node.GridStartCorner=value.String;break;
            case "HorizontalAlignment":node.HorizontalAlignment=value.String;break;
            case "VerticalAlignment":node.VerticalAlignment=value.String;break;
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

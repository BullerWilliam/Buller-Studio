using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private DynValue QueryLocalPath2DGeometry(SceneNode node,string method,DynValue parameter)
    {
        SynchronizeInstances();
        if(!instances.ContainsKey(node.Id))return DynValue.Nil;
        var data=node.Path2D??new();
        bool needsParameter=method!="GetLength"&&method!="GetBoundingRect";
        if(needsParameter&&(data.Points.Count<2||parameter.Type!=DataType.Number||!double.IsFinite(parameter.Number)||parameter.Number<0||parameter.Number>1))
            throw new ScriptRuntimeException("Path2D requires two points and a finite parameter from 0 to 1.");
        bool scales=data.Points.Any(p=>new[]{p.Position,p.LeftTangent,p.RightTangent}.Any(v=>v.Length==4&&(v[0]!=0||v[2]!=0)));
        var size=scales?ResolveLocalPath2DParentSize(node):(0d,0d);
        LocalPath2DGeometry geometry;
        try{geometry=new(data,size.Item1,size.Item2);}
        catch(ArgumentException error){throw new ScriptRuntimeException(error.Message);}
        if(method=="GetLength")return DynValue.NewNumber(geometry.Length);
        if(method=="GetBoundingRect")return RectValue(geometry.Bounds());
        var t=parameter.Number;
        if(method.EndsWith("ArcLength",StringComparison.Ordinal))t=geometry.ArcParameter(t);
        return method=="GetPositionOnCurveArcLength"?Path2DUdim(data.Sample(t)):Vector2Value(geometry.Tangent(t));
    }

    private (double Width,double Height) ResolveLocalPath2DParentSize(SceneNode path)
    {
        if(FindParentNode(path) is not {} parent)throw new ScriptRuntimeException("Scaled Path2D points require a laid-out parent.");
        if(localGuiGeometryProvider is not null&&IsRenderedLocalGui(parent))
        {
            var actual=localGuiGeometryProvider(parent);
            if(actual.Length is 4 or 5&&actual.All(double.IsFinite)&&actual[2]>=0&&actual[3]>=0)return (actual[2],actual[3]);
        }
        var ancestors=new List<SceneNode>();
        SceneNode? cursor=parent;
        while(cursor is not null&&IsGuiObject(cursor))
        {
            ancestors.Add(cursor);
            if(ancestors.Count>128)throw new ScriptRuntimeException("Path2D parent hierarchy is too deep.");
            cursor=FindParentNode(cursor);
        }
        double width=localGuiWidth,height=localGuiHeight;
        if(cursor?.Type=="SurfaceGui"&&cursor.SurfaceGuiSizingMode=="FixedSize"){width=cursor.SurfaceGuiCanvasSize[0];height=cursor.SurfaceGuiCanvasSize[1];}
        else if(cursor?.Type!="ScreenGui"&&ancestors.Count==0||cursor?.Type is "SurfaceGui" or "BillboardGui")
            throw new ScriptRuntimeException("Scaled Path2D points require local layout dimensions.");
        else if(cursor?.Type!="ScreenGui"&&ancestors.Count>0&&ancestors[^1].SizeScale.Any(v=>v!=0))
            throw new ScriptRuntimeException("Scaled Path2D points require a resolved GUI root.");
        foreach(var item in ancestors.AsEnumerable().Reverse())
        {
            if(item.AutomaticSize!="None"&&item.Type!="ScrollingFrame"||
                item.Children.Any(n=>n.Type is "UIScale" or "UIAspectRatio" or "UIAspectRatioConstraint" or "UISizeConstraint")||
                FindParentNode(item)?.Children.Any(n=>n.Type is "UIListLayout" or "UIGridLayout" or "UITableLayout" or "UIPageLayout" or "UIPadding")==true)
                throw new ScriptRuntimeException("Complex Path2D layout requires the measured local GUI geometry.");
            double nextWidth=Math.Max(1,item.SizeScale[0]*(item.SizeConstraint=="RelativeYY"?height:width)+item.Size[0]);
            double nextHeight=Math.Max(1,item.SizeScale[1]*(item.SizeConstraint=="RelativeXX"?width:height)+item.Size[1]);
            width=nextWidth;height=nextHeight;
        }
        if(!double.IsFinite(width)||!double.IsFinite(height)||width<0||height<0||width>100000000||height>100000000)
            throw new ScriptRuntimeException("Invalid local Path2D dimensions.");
        return(width,height);
    }
}

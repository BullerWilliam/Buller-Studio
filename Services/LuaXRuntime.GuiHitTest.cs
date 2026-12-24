using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private Func<double,double,IReadOnlyList<SceneNode>>? localGuiHitTest;

    public void SetLocalGuiHitTest(Func<double,double,IReadOnlyList<SceneNode>>? hitTest) => localGuiHitTest=hitTest;

    private DynValue GetLocalGuiObjectsAtPosition(SceneNode root, Table instance, CallbackArguments args)
    {
        var index=GetInstanceMethodArgumentIndex(root,args);
        if (!IsLiveInstance(root,instance) || args.Count!=index+2
            || args[index].Type!=DataType.Number || args[index+1].Type!=DataType.Number
            || !double.IsFinite(args[index].Number) || !double.IsFinite(args[index+1].Number))
            throw new ScriptRuntimeException("GetGuiObjectsAtPosition requires two finite screen coordinates.");
        if (GetLocalPlayerNode() is not { } player || !player.Children.Contains(root))
            throw new ScriptRuntimeException("GUI hit testing requires the local PlayerGui.");
        var result=new Table(script);
        var x=args[index].Number;
        var y=args[index+1].Number;
        if(x<0 || y<0 || x>=localGuiWidth || y>=localGuiHeight) return DynValue.NewTable(result);
        if(localGuiHitTest is null) throw new ScriptRuntimeException("Local GUI hit testing requires a rendered player viewport.");
        SynchronizeInstances();
        var visible=new HashSet<SceneNode>();
        foreach(var screen in root.Children.Where(node=>node.Type=="ScreenGui" && node.Enabled && node.Visible))
            CollectVisibleGuiObjects(screen, visible);
        var seen=new HashSet<string>(StringComparer.Ordinal);
        var count=0;
        foreach(var hit in localGuiHitTest(x,y))
        {
            if(!visible.Contains(hit) || !seen.Add(hit.Id) || !instances.TryGetValue(hit.Id,out var hitInstance)) continue;
            result.Set(++count,DynValue.NewTable(hitInstance));
        }
        return DynValue.NewTable(result);
    }

    private void CollectVisibleGuiObjects(SceneNode parent, HashSet<SceneNode> visible)
    {
        foreach(var child in parent.Children)
        {
            if(!IsGuiObject(child) || !child.Visible) continue;
            visible.Add(child);
            CollectVisibleGuiObjects(child,visible);
        }
    }
}

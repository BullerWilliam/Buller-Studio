using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private static bool IsLocalPartPivotOffset(SceneNode node,string name)=>SceneNodeTypes.IsBasePart(node)&&name.Equals("PivotOffset",StringComparison.OrdinalIgnoreCase);

    private DynValue GetLocalPartPivot(SceneNode node)=>node.BasePartPivotOffset is null?GetBasePartCFrame(node):
        TryReadLiveAttachmentFrame(node,out var body)&&CFrameDirection.TryCompose(body,node.BasePartPivotOffset,false,out var pivot)?MakeCFrame(pivot):DynValue.Nil;

    private DynValue SetLocalPartPivotOffset(SceneNode node,DynValue value)
    {
        if(!instances.ContainsKey(node.Id)||!IsTypedValue(value,"CFrame")||!cframeComponents.TryGetValue(value.Table,out var offset)||
            !CFrameDirection.IsRigid(offset)||offset.Take(3).Any(v=>Math.Abs(v)>1000000))
            throw new ScriptRuntimeException("PivotOffset expects a finite bounded rigid CFrame on a live BasePart.");
        if(SceneModelService.PartPivotOffset(node).SequenceEqual(offset))return DynValue.Nil;
        node.BasePartPivotOffset=offset.SequenceEqual(SceneNode.IdentityCFrame())?null:[..offset];
        RefreshBasePartModelAncestors(node);NotifyPropertyChanged(node,"PivotOffset",MakeCFrame(SceneModelService.PartPivotOffset(node)));
        return DynValue.Nil;
    }
}

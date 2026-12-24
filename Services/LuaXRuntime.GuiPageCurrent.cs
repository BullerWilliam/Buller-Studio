using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private static bool IsLocalPageCurrentMember(SceneNode node,string name)=>node.Type=="UIPageLayout" && name.Equals("CurrentPage",StringComparison.OrdinalIgnoreCase);

    private DynValue GetLocalCurrentPage(SceneNode layout)=>instances.ContainsKey(layout.Id)&&GetCurrentPage(layout) is { } page&&instances.TryGetValue(page.Id,out var instance)
        ?DynValue.NewTable(instance):DynValue.Nil;
}

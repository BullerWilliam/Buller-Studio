using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private static bool IsLocalPartShape(SceneNode node,string property)=>node.Type=="Part"&&property.Equals("Shape",StringComparison.OrdinalIgnoreCase);

    private DynValue SetLocalPartShape(SceneNode node,DynValue value)
    {
        if(!instances.ContainsKey(node.Id)||value.Type!=DataType.String||!SceneNodeTypes.IsPartShape(value.String))
            throw new ScriptRuntimeException("Part.Shape requires one of the five PartType values on a live Part.");
        if(node.Shape==value.String)return DynValue.Nil;
        node.Shape=value.String;
        NotifyPropertyChanged(node,"Shape",value);
        return DynValue.Nil;
    }
}

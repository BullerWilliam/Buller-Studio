using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private static string? FaceControlProperty(SceneNode node, string name) =>
        FaceControlsData.IsFaceControls(node) ? FaceControlsData.CanonicalProperty(name) : null;

    private DynValue SetFaceControlProperty(SceneNode node, string name, DynValue value)
    {
        if (!instances.ContainsKey(node.Id)) return DynValue.Nil;
        var controls = node.FaceControls ?? new FaceControlsData();
        var before = controls.Get(name);
        if (value.Type != DataType.Number || !controls.TrySet(name, value.Number))
            throw new ScriptRuntimeException("FaceControls property must be a finite number.");
        node.FaceControls = controls;
        var after = controls.Get(name);
        if (before != after) NotifyPropertyChanged(node, name, DynValue.NewNumber(after));
        return DynValue.Nil;
    }
}

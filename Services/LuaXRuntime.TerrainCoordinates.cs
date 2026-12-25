using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private void InstallLocalTerrainCoordinateApi(SceneNode terrain, Table instance)
    {
        foreach (var name in new[] { "CellCenterToWorld", "CellCornerToWorld" })
            instance.Set(name, DynValue.NewCallback((_, args) =>
            {
                var i = GetInstanceMethodArgumentIndex(terrain, args); if (!IsLiveInstance(terrain, instance) || args.Count != i + 3 || Enumerable.Range(0, 3).Any(n => args[i + n].Type != DataType.Number || !double.IsFinite(args[i + n].Number) || args[i + n].Number != Math.Truncate(args[i + n].Number) || Math.Abs(args[i + n].Number) > 250000)) throw new ScriptRuntimeException($"Terrain:{name} expects three integer coordinates.");
                var offset = name == "CellCenterToWorld" ? TerrainCellSize / 2 : 0; return VectorValue(VectorArray(new System.Numerics.Vector3((float)(args[i].Number * TerrainCellSize + offset), (float)(args[i + 1].Number * TerrainCellSize + offset), (float)(args[i + 2].Number * TerrainCellSize + offset))));
            }));
        instance.Set("WorldToCell", DynValue.NewCallback((_, args) =>
        {
            var i = GetInstanceMethodArgumentIndex(terrain, args); if (!IsLiveInstance(terrain, instance) || args.Count != i + 1 || !TryReadVector3(args[i], out var position) || position.X is < -1000000 or > 1000000 || position.Y is < -1000000 or > 1000000 || position.Z is < -1000000 or > 1000000) throw new ScriptRuntimeException("Terrain:WorldToCell expects a finite bounded Vector3.");
            return VectorValue(VectorArray(new System.Numerics.Vector3(MathF.Floor(position.X / TerrainCellSize), MathF.Floor(position.Y / TerrainCellSize), MathF.Floor(position.Z / TerrainCellSize))));
        }));
    }
}

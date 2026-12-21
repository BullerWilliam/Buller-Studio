using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private readonly Dictionary<CurveRotationOrder, Table> curveRotationItems = new();

    private void InstallCurveRotationOrders(Table enumTable)
    {
        var orders = new Table(script);
        foreach (var order in Enum.GetValues<CurveRotationOrder>())
        {
            var item = new Table(script);
            runtimeTypeTags.Add(item, new LuaXTypeTag("EnumItem"));
            item.Set("Name", DynValue.NewString(order.ToString()));
            item.Set("Value", DynValue.NewNumber((int)order));
            item.Set("EnumType", DynValue.NewTable(orders));
            item.ReadOnly = true;
            curveRotationItems[order] = item;
            orders.Set(order.ToString(), DynValue.NewTable(item));
        }
        orders.ReadOnly = true;
        enumTable.Set("RotationOrder", DynValue.NewTable(orders));
    }

    private DynValue GetEulerCurveOrder(SceneNode node) =>
        DynValue.NewTable(curveRotationItems.GetValueOrDefault(node.EulerCurveOrder) ?? curveRotationItems[CurveRotationOrder.XYZ]);

    private DynValue SetEulerCurveOrder(SceneNode node, DynValue value)
    {
        if (value.Type != DataType.Table) return DynValue.Nil;
        foreach (var (candidate, item) in curveRotationItems)
        {
            if (!ReferenceEquals(value.Table, item)) continue;
            if (node.EulerCurveOrder != candidate)
            {
                node.EulerCurveOrder = candidate;
                NotifyPropertyChanged(node, "RotationOrder", value);
            }
            break;
        }
        return DynValue.Nil;
    }
}

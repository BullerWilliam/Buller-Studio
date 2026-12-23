using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private Table? proximityPromptInputTypeEnum;

    private void InstallProximityPromptInputTypes(Table enumTable)
    {
        var items = new Table(script);
        foreach (var (name, value) in new[] { ("Keyboard", 0), ("Gamepad", 1), ("Touch", 2) })
        {
            var item = new Table(script);
            runtimeTypeTags.Add(item, new LuaXTypeTag("EnumItem"));
            item.Set("Name", DynValue.NewString(name));
            item.Set("Value", DynValue.NewNumber(value));
            item.Set("EnumType", DynValue.NewTable(items));
            item.ReadOnly = true;
            items.Set(name, DynValue.NewTable(item));
        }
        items.ReadOnly = true;
        proximityPromptInputTypeEnum = items;
        enumTable.Set("ProximityPromptInputType", DynValue.NewTable(items));
    }

    private DynValue CreatePromptServiceSignal(string eventName) =>
        DynValue.NewTable(CreateClickDetectorSignal($"service::{eventName}", eventName, proximityPromptServiceCallbacks));

    private void FanOutPromptEvent(DynValue prompt, string eventName, DynValue player, string inputType, bool validPlayer)
    {
        var serviceName = eventName == "TriggerEnded" ? "PromptTriggerEnded" : eventName;
        if (!proximityPromptServiceCallbacks.TryGetValue($"service::{serviceName}", out var callbacks)) return;
        var clientOnly = eventName is "PromptShown" or "PromptHidden" or "IndicatorShown" or "IndicatorHidden";
        var withPlayer = eventName is "PromptButtonHoldBegan" or "PromptButtonHoldEnded" or "TriggerEnded";
        if (!clientOnly && !withPlayer || withPlayer && !validPlayer) return;
        var enumItem = eventName == "PromptShown"
            ? proximityPromptInputTypeEnum?.Get(inputType) ?? DynValue.Nil : DynValue.Nil;
        if (eventName == "PromptShown" && !IsTypedValue(enumItem, "EnumItem")) return;
        foreach (var callback in callbacks.ToArray())
        {
            if (clientOnly && !IsClientScriptContext(FindScriptNode(callback.GameScript.Id))) continue;
            if (eventName == "PromptShown") StartConnectedInteractionCallback(callback, prompt, enumItem);
            else if (withPlayer) StartConnectedInteractionCallback(callback, prompt, player);
            else StartConnectedInteractionCallback(callback, prompt);
        }
    }
}

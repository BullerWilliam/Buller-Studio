using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private readonly Func<LocalTextMeasureRequest, (double Width, double Height)>? textMeasurement;

    private void InstallLocalTextFontEnum(Table enums)
    {
        var font = new Table(script);
        foreach (var name in LocalTextFontMap.LegacyNames) font.Set(name, DynValue.NewString(name));
        font.Set("Unknown",DynValue.NewString("Unknown"));
        font.ReadOnly = true;
        enums.Set("Font", DynValue.NewTable(font));
    }

    private Table CreateLocalTextService()
    {
        var service = new Table(script);
        runtimeTypeTags.Add(service, new LuaXTypeTag("TextService"));
        service.Set("Name", DynValue.NewString("TextService"));
        service.Set("ClassName", DynValue.NewString("TextService"));
        service.Set("IsA", DynValue.NewCallback((_, args) =>
        {
            var i = GetServiceMethodArgumentIndex(service, args);
            return DynValue.NewBoolean(args.Count == i+1 && args[i].Type == DataType.String && args[i].String is "TextService" or "Instance");
        }));
        service.Set("GetTextSize", DynValue.NewCallback((_, args) =>
        {
            var i = GetServiceMethodArgumentIndex(service, args);
            if (args.Count != i+4 || args[i].Type != DataType.String || args[i+1].Type != DataType.Number
                || Math.Truncate(args[i+1].Number) != args[i+1].Number || args[i+2].Type != DataType.String
                || !LocalTextFontMap.TryLegacyFont(args[i+2].String, out var font)
                || !TryReadVector2(args[i+3], out var frameSize) || frameSize.Any(n => n < 0))
                throw new ScriptRuntimeException("GetTextSize expects text, an integer size, a supported local Enum.Font, and a nonnegative Vector2 frame size.");
            return MeasureLocalText(args[i].String, args[i+1].Number, font, frameSize[0], frameSize[1]);
        }));
        service.Set("GetTextBoundsAsync", DynValue.NewCallback((_, args) =>
        {
            var i = GetServiceMethodArgumentIndex(service, args);
            if (args.Count != i+1 || ReadLiveInstance(args[i]) is not { Type: "GetTextBoundsParams" } node)
                throw new ScriptRuntimeException("GetTextBoundsAsync expects a live GetTextBoundsParams.");
            var data = node.TextBoundsParameters ?? new TextBoundsParametersData();
            if (data.RichText) throw new ScriptRuntimeException("Local text measurement does not support rich-text markup.");
            return MeasureLocalText(data.Text, data.Size, data.Font, data.Width, 0);
        }));
        service.ReadOnly = true;
        return service;
    }

    private DynValue MeasureLocalText(string text, double size, LocalFontFaceData font, double width, double height)
    {
        if (text.Length > 16384 || !double.IsFinite(size) || size <= 0 || size > 1000
            || !double.IsFinite(width) || width < 0 || !double.IsFinite(height) || height < 0)
            throw new ScriptRuntimeException("Local text measurement input exceeds supported bounds.");
        if (!LocalTextFontMap.TryNativeFont(font, out var family, out var weight, out var italic))
            throw new ScriptRuntimeException("This font family has no local text measurement mapping.");
        if (textMeasurement is null) throw new ScriptRuntimeException("The local text measurement host is unavailable.");
        var request = new LocalTextMeasureRequest(text, size, family, weight, italic, Math.Min(width, 1000000), Math.Min(height, 1000000));
        var bounds = textMeasurement(request);
        if (!double.IsFinite(bounds.Width) || !double.IsFinite(bounds.Height) || bounds.Width < 0 || bounds.Height < 0
            || bounds.Width > float.MaxValue || bounds.Height > float.MaxValue)
            throw new ScriptRuntimeException("The local text measurement host returned invalid bounds.");
        return Vector2Value([(float)Math.Ceiling(bounds.Width),(float)Math.Ceiling(bounds.Height)]);
    }
}

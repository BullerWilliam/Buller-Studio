using System.Runtime.CompilerServices;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private sealed class LocalEditableImage(int width, int height)
    {
        public int Width { get; } = width;
        public int Height { get; } = height;
        public byte[]? Pixels { get; set; } = new byte[width * height * 4];
        public long Revision { get; set; }
    }

    private readonly ConditionalWeakTable<Table, LocalEditableImage> editableImages = new();
    private readonly List<WeakReference<LocalEditableImage>> editableImageBudget = [];

    private Table CreateLocalAssetService()
    {
        var service = new Table(script);
        runtimeTypeTags.Add(service, new LuaXTypeTag("AssetService"));
        service.Set("Name", DynValue.NewString("AssetService"));
        service.Set("ClassName", DynValue.NewString("AssetService"));
        service.Set("IsA", DynValue.NewCallback((_, args) =>
        {
            var i = GetServiceMethodArgumentIndex(service, args);
            return DynValue.NewBoolean(args.Count == i + 1 && args[i].Type == DataType.String && args[i].String is "Object" or "Instance" or "AssetService");
        }));
        service.Set("CreateEditableImage", DynValue.NewCallback((_, args) =>
        {
            var i = GetServiceMethodArgumentIndex(service, args);
            if (args.Count > i + 1) throw new ScriptRuntimeException("CreateEditableImage expects optional image options.");
            int width = 512, height = 512;
            if (args.Count == i + 1 && !args[i].IsNil())
            {
                if (args[i].Type != DataType.Table || runtimeTypeTags.TryGetValue(args[i].Table, out var ignoredTag))
                    throw new ScriptRuntimeException("CreateEditableImage expects a Size option.");
                var options = args[i].Table;
                if (options.Pairs.Any(pair => pair.Key.Type != DataType.String || pair.Key.String != "Size"))
                    throw new ScriptRuntimeException("Only local EditableImage Size is supported.");
                var size = options.Get("Size");
                if (!size.IsNil()) (width, height) = EditableIntegerVector(size, 1, 512);
            }
            return AllocateLocalEditableImage(width, height);
        }));
        InstallLocalOpaqueImageMethods(service);
        InstallLocalSurfaceAppearanceFactory(service);
        InstallLocalObjMeshFactory(service);
        InstallLocalEditableMeshFactory(service);
        service.ReadOnly = true;
        return service;
    }

    private DynValue AllocateLocalEditableImage(int width, int height, byte[]? source = null)
    {
        editableImageBudget.RemoveAll(reference => !reference.TryGetTarget(out var state) || state.Pixels is null);
        long allocated = 0;
        foreach (var reference in editableImageBudget)
            if (reference.TryGetTarget(out var state) && state.Pixels is { } pixels) allocated += pixels.LongLength;
        if (editableImageBudget.Count >= 128 || allocated + (long)width * height * 4 > 8L * LocalBufferLimit) return DynValue.Nil;
        return DynValue.NewTable(CreateEditableImageHandle(width, height, source));
    }

    private Table CreateEditableImageHandle(int width, int height, byte[]? source)
    {
        var state = new LocalEditableImage(width, height);
        if (source is not null) source.CopyTo(state.Pixels!, 0);
        var image = new Table(script);
        runtimeTypeTags.Add(image, new LuaXTypeTag("EditableImage"));
        editableImages.Add(image, state);
        editableImageBudget.Add(new WeakReference<LocalEditableImage>(state));
        image.Set("ClassName", DynValue.NewString("EditableImage"));
        image.Set("Size", Vector2Value([width, height]));
        image.Set("IsA", DynValue.NewCallback((_, args) =>
        {
            var i = GetServiceMethodArgumentIndex(image, args);
            return DynValue.NewBoolean(args.Count == i + 1 && args[i].Type == DataType.String && args[i].String is "Object" or "EditableImage");
        }));
        image.Set("Destroy", DynValue.NewCallback((_, args) =>
        {
            if (args.Count != GetServiceMethodArgumentIndex(image, args)) throw new ScriptRuntimeException("Destroy expects no arguments.");
            if(state.Pixels is not null){state.Pixels=null;state.Revision++;}
            return DynValue.Nil;
        }));
        image.Set("ReadPixelsBuffer", DynValue.NewCallback((_, args) =>
        {
            var i = GetServiceMethodArgumentIndex(image, args);
            if (args.Count != i + 2) throw new ScriptRuntimeException("ReadPixelsBuffer expects position and size.");
            var pixels = LiveEditablePixels(state);
            var (x, y, w, h) = EditableReadRegion(state, args[i], args[i + 1]);
            var copy = new byte[w * h * 4];
            for (int row = 0; row < h; row++)
                Buffer.BlockCopy(pixels, ((y + row) * width + x) * 4, copy, row * w * 4, w * 4);
            return NewBuffer(copy);
        }));
        image.Set("WritePixelsBuffer", DynValue.NewCallback((_, args) =>
        {
            var i = GetServiceMethodArgumentIndex(image, args);
            if (args.Count != i + 3) throw new ScriptRuntimeException("WritePixelsBuffer expects position, size and buffer.");
            var pixels = LiveEditablePixels(state);
            var (x, y, w, h) = EditableReadRegion(state, args[i], args[i + 1]);
            var source = ReadBuffer(args[i + 2]);
            if (source.Length != w * h * 4) throw new ScriptRuntimeException("EditableImage RGBA buffer length does not match the region.");
            for (int row = 0; row < h; row++)
                Buffer.BlockCopy(source, row * w * 4, pixels, ((y + row) * width + x) * 4, w * 4);
            state.Revision++;
            return DynValue.Nil;
        }));
        image.Set("DrawRectangle", DynValue.NewCallback((_, args) =>
        {
            var i = GetServiceMethodArgumentIndex(image, args);
            if (args.Count < i + 3 || args.Count > i + 6) throw new ScriptRuntimeException("DrawRectangle expects position, size, color and optional blending arguments.");
            var pixels = LiveEditablePixels(state);
            var (x, y) = EditableIntegerVector(args[i], -1000000, 1000000);
            var (w, h) = EditableIntegerVector(args[i + 1], 1, 1000000);
            var color = args[i + 2];
            if (!IsTypedValue(color, "Color3")) throw new ScriptRuntimeException("DrawRectangle expects a Color3.");
            double transparency = 0;
            if (args.Count > i + 3 && !args[i + 3].IsNil())
            {
                if (args[i + 3].Type != DataType.Number || !double.IsFinite(args[i + 3].Number)
                    || args[i + 3].Number is < 0 or > 1) throw new ScriptRuntimeException("Invalid rectangle transparency.");
                transparency = args[i + 3].Number;
            }
            var blend = EditableBlendOption(args, i + 4, "Overwrite");
            var r = EditableChannel(color.Table.Get("R").Number);
            var g = EditableChannel(color.Table.Get("G").Number);
            var b = EditableChannel(color.Table.Get("B").Number);
            var a = EditableChannel(1 - transparency);
            for (int row = Math.Max(0, y); row < Math.Min(height, y + h); row++)
            for (int column = Math.Max(0, x); column < Math.Min(width, x + w); column++)
                CompositeEditablePixel(pixels, (row * width + column) * 4, r, g, b, a, blend);
            state.Revision++;
            return DynValue.Nil;
        }));
        image.Set("DrawImage", DynValue.NewCallback((_, args) =>
        {
            var i = GetServiceMethodArgumentIndex(image, args);
            if (args.Count < i + 2 || args.Count > i + 4) throw new ScriptRuntimeException("DrawImage expects position, image and supported blending.");
            var pixels = LiveEditablePixels(state);
            var (x, y) = EditableIntegerVector(args[i], -1000000, 1000000);
            if (args[i + 1].Type != DataType.Table || !editableImages.TryGetValue(args[i + 1].Table, out var source))
                throw new ScriptRuntimeException("DrawImage expects an EditableImage.");
            var sourcePixels = LiveEditablePixels(source);
            var blend = EditableBlendOption(args, i + 2, "AlphaBlend");
            if (ReferenceEquals(sourcePixels, pixels)) sourcePixels = (byte[])sourcePixels.Clone();
            for (int row = Math.Max(0, y); row < Math.Min(height, y + source.Height); row++)
            for (int column = Math.Max(0, x); column < Math.Min(width, x + source.Width); column++)
            {
                int offset = ((row - y) * source.Width + column - x) * 4;
                CompositeEditablePixel(pixels, (row * width + column) * 4, sourcePixels[offset], sourcePixels[offset + 1],
                    sourcePixels[offset + 2], sourcePixels[offset + 3], blend);
            }
            state.Revision++;
            return DynValue.Nil;
        }));
        image.ReadOnly = true;
        return image;
    }

    private static byte[] LiveEditablePixels(LocalEditableImage state) =>
        state.Pixels ?? throw new ScriptRuntimeException("EditableImage has been destroyed.");

    private (int X, int Y) EditableIntegerVector(DynValue value, int min, int max)
    {
        if (!TryReadVector2(value, out var vector) || vector.Any(component => component < min || component > max || component != MathF.Truncate(component)))
            throw new ScriptRuntimeException("Expected an integral Vector2 within local image bounds.");
        return ((int)vector[0], (int)vector[1]);
    }

    private (int X, int Y, int Width, int Height) EditableReadRegion(LocalEditableImage image, DynValue position, DynValue size)
    {
        var (x, y) = EditableIntegerVector(position, 0, 512);
        var (w, h) = EditableIntegerVector(size, 1, 512);
        if (x + w > image.Width || y + h > image.Height) throw new ScriptRuntimeException("EditableImage region exceeds image bounds.");
        return (x, y, w, h);
    }

    private static bool EditableBlendOption(CallbackArguments args, int i, string fallback)
    {
        var mode = args.Count <= i || args[i].IsNil() ? fallback : args[i].Type == DataType.String ? args[i].String : string.Empty;
        if (mode is not ("Overwrite" or "BlendSourceOver"))
            throw new ScriptRuntimeException("Local image drawing supports explicit Overwrite or BlendSourceOver.");
        if (args.Count > i + 1 && !args[i + 1].IsNil() && (args[i + 1].Type != DataType.String || args[i + 1].String != "Default"))
            throw new ScriptRuntimeException("Local image drawing supports default alpha mode only.");
        return mode == "BlendSourceOver";
    }

    private static byte EditableChannel(double value) => (byte)Math.Round(Math.Clamp(value, 0, 1) * 255, MidpointRounding.AwayFromZero);

    private static void CompositeEditablePixel(byte[] pixels, int offset, byte r, byte g, byte b, byte a, bool blend)
    {
        if (!blend || a == 255)
        {
            pixels[offset] = r;
            pixels[offset + 1] = g;
            pixels[offset + 2] = b;
            pixels[offset + 3] = a;
            return;
        }
        if (a == 0) return;
        var sourceAlpha = a / 255d;
        var destinationWeight = pixels[offset + 3] / 255d * (1 - sourceAlpha);
        var outputAlpha = sourceAlpha + destinationWeight;
        pixels[offset] = EditableChannel((r * sourceAlpha + pixels[offset] * destinationWeight) / (outputAlpha * 255));
        pixels[offset + 1] = EditableChannel((g * sourceAlpha + pixels[offset + 1] * destinationWeight) / (outputAlpha * 255));
        pixels[offset + 2] = EditableChannel((b * sourceAlpha + pixels[offset + 2] * destinationWeight) / (outputAlpha * 255));
        pixels[offset + 3] = EditableChannel(outputAlpha);
    }

    private void DestroyLocalEditableImages()
    {
        foreach (var reference in editableImageBudget)
            if (reference.TryGetTarget(out var image)) image.Pixels = null;
        editableImageBudget.Clear();
    }
}

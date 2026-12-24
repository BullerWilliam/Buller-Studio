using BullerStudio.Models;
using WattleScript.Interpreter;

namespace BullerStudio.Services;

public sealed partial class LuaXRuntime
{
    private void InstallHandleAdornmentEnums(Table enums)
    {
        foreach (var (name, values) in new[] { ("AdornShading", LocalHandleAdornmentData.Shadings), ("AdornCullingMode", LocalHandleAdornmentData.CullingModes), ("HandlesStyle", LocalHandleAdornmentData.HandlesStyles) })
        {
            var items = new Table(script);
            foreach (var value in values) items.Set(value, DynValue.NewString(value));
            enums.Set(name, DynValue.NewTable(items));
        }
    }

    private DynValue MakePartHandleMask(int mask,bool axes)
    {
        var table=new Table(script) { MetaTable=axes?axesMetatable:facesMetatable };
        runtimeTypeTags.Add(table,new LuaXTypeTag(axes?"Axes":"Faces"));
        if(axes)
            for(int i=0;i<AxisFaceGeometry.AxisNames.Length;i++)table.Set(AxisFaceGeometry.AxisNames[i],DynValue.NewBoolean((mask&(1<<i))!=0));
        for(int i=0;i<AxisFaceGeometry.FaceNames.Length;i++)table.Set(AxisFaceGeometry.FaceNames[i],DynValue.NewBoolean((mask&(1<<(axes?i%3:i)))!=0));
        table.ReadOnly=true;
        return DynValue.NewTable(table);
    }

    private static string? LocalHandleProperty(SceneNode node, string name) =>
        LocalHandleAdornmentData.IsLocalAdornment(node) ? LocalHandleAdornmentData.Properties(node).FirstOrDefault(candidate => candidate.Equals(name, StringComparison.OrdinalIgnoreCase)) : null;

    private DynValue GetLocalHandleProperty(SceneNode node, string name)
    {
        var data = node.LocalHandleAdornment ?? new LocalHandleAdornmentData();
        return name switch
        {
            "Adornee" => FindNode(node.Adornee) is { } target && LocalHandleAdornmentData.CanTarget(node, target) ? GetObjectValueReference(node.Adornee) : DynValue.Nil,
            "Color3" => CreateColor(data.Color[0], data.Color[1], data.Color[2]),
            "Color" => MakeBrickColor(BrickColorPalette.Closest(data.Color[0], data.Color[1], data.Color[2])),
            "Transparency" => DynValue.NewNumber(data.Transparency),
            "Visible" => DynValue.NewBoolean(data.Visible),
            "TargetSurface" => DynValue.NewString(data.TargetSurface),
            "Style" => DynValue.NewString(data.HandlesStyle),
            "Faces" => MakePartHandleMask(data.HandlesFaces,false),
            "Axes" => MakePartHandleMask(data.ArcAxes,true),
            "CFrame" => MakeCFrame([.. data.Frame]),
            "SizeRelativeOffset" => VectorValue([.. data.SizeRelativeOffset]),
            "Image" => DynValue.NewString(LocalImageAdornmentAsset.UriValue(node.Asset)),
            "ImageContent" => MakeUriContent(LocalImageAdornmentAsset.UriValue(node.Asset)),
            "Size" when node.Type == "ImageHandleAdornment" => Vector2Value([.. data.ImageSize]),
            "Size" when node.Type == "PyramidHandleAdornment" => DynValue.NewNumber(data.PyramidSize),
            "Size" => VectorValue([.. data.Size]),
            "Sides" => DynValue.NewNumber(data.Sides),
            "Length" => DynValue.NewNumber(data.Length),
            "Thickness" => DynValue.NewNumber(data.Thickness),
            "Scale" => VectorValue([.. data.WireframeScale]),
            "Radius" => DynValue.NewNumber(data.Radius),
            "Height" => DynValue.NewNumber(data.Height),
            "InnerRadius" => DynValue.NewNumber(data.InnerRadius),
            "Angle" => DynValue.NewNumber(data.Angle),
            "Hollow" => DynValue.NewBoolean(data.Hollow),
            "AlwaysOnTop" => DynValue.NewBoolean(data.AlwaysOnTop),
            "DoubleSided" => DynValue.NewBoolean(data.DoubleSided),
            "ZIndex" => DynValue.NewNumber(data.ZIndex),
            "AdornCullingMode" => DynValue.NewString(data.AdornCullingMode),
            "Shading" => DynValue.NewString(data.Shading),
            _ => DynValue.Nil
        };
    }

    private DynValue SetLocalHandleProperty(SceneNode node, string name, DynValue value)
    {
        if (!instances.ContainsKey(node.Id)) return DynValue.Nil;
        var data = node.LocalHandleAdornment ?? new LocalHandleAdornmentData();
        switch (name)
        {
            case "Image" or "ImageContent":
                string uri;
                if(name=="ImageContent")
                {
                    if(value.Type!=DataType.Table || !uriContents.TryGetValue(value.Table,out var content)) throw new ScriptRuntimeException("Expected URI or empty Content.");
                    uri=content.Uri;
                }
                else
                {
                    if(value.Type!=DataType.String)throw new ScriptRuntimeException("Expected image URI or project asset path.");
                    uri=value.String;
                }
                if(!LocalImageAdornmentAsset.TryNormalize(uri,out var normalized))throw new ScriptRuntimeException("Invalid image URI or project asset path.");
                if(node.Asset==normalized)return DynValue.Nil;
                node.Asset=normalized;
                NotifyPropertyChanged(node,"Image",GetLocalHandleProperty(node,"Image"));
                NotifyPropertyChanged(node,"ImageContent",GetLocalHandleProperty(node,"ImageContent"));
                return DynValue.Nil;
            case "Size" when node.Type == "ImageHandleAdornment":
                if(!TryReadVector2(value,out var dimensions)||dimensions.Any(component=>component<0))throw new ScriptRuntimeException("Expected nonnegative finite Vector2 image size.");
                if(data.ImageSize.SequenceEqual(dimensions))return DynValue.Nil;
                data.ImageSize=[.. dimensions];break;
            case "Style":
                if(value.Type!=DataType.String||!LocalHandleAdornmentData.HandlesStyles.Contains(value.String))
                    throw new ScriptRuntimeException("Expected HandlesStyle.");
                if(data.HandlesStyle==value.String)return DynValue.Nil;
                data.HandlesStyle=value.String;break;
            case "Faces" or "Axes":
                bool axes=name=="Axes";
                if(!IsTypedValue(value,name))throw new ScriptRuntimeException("Expected "+name+" value.");
                var names=axes?AxisFaceGeometry.AxisNames:AxisFaceGeometry.FaceNames;
                int mask=0;
                for(int i=0;i<names.Length;i++)
                {
                    var member=value.Table.Get(names[i]);
                    if(member.Type!=DataType.Boolean)throw new ScriptRuntimeException("Invalid "+name+" value.");
                    if(member.Boolean)mask|=1<<i;
                }
                if((axes?data.ArcAxes:data.HandlesFaces)==mask)return DynValue.Nil;
                if(axes)data.ArcAxes=mask;else data.HandlesFaces=mask;break;
            case "TargetSurface":
                if (value.Type != DataType.String || !LocalHandleAdornmentData.TargetSurfaces.Contains(value.String))
                    throw new ScriptRuntimeException("Expected NormalId.");
                if (data.TargetSurface == value.String) return DynValue.Nil;
                data.TargetSurface = value.String; break;
            case "Adornee":
                var reference = value.IsNil() ? null : ReadLiveInstance(value);
                if (!value.IsNil() && !LocalHandleAdornmentData.CanTarget(node, reference)) throw new ScriptRuntimeException("Expected a supported live adornee or nil.");
                var id = reference?.Id ?? string.Empty;
                if (node.Adornee == id) return DynValue.Nil;
                node.Adornee = id; break;
            case "Color3" or "Color":
                float[] color;
                if (name == "Color3")
                {
                    if (!TryReadContrastColor(value, out color)) throw new ScriptRuntimeException("Expected Color3.");
                }
                else
                {
                    if (!IsTypedValue(value, "BrickColor")) throw new ScriptRuntimeException("Expected BrickColor.");
                    var brick = BrickColorPalette.FromNumber((int)value.Table.Get("Number").Number);
                    color = [brick.Red / 255f, brick.Green / 255f, brick.Blue / 255f];
                }
                if (data.Color.SequenceEqual(color)) return DynValue.Nil;
                var oldBrick = BrickColorPalette.Closest(data.Color[0], data.Color[1], data.Color[2]).Number;
                data.Color = color;
                node.LocalHandleAdornment = data;
                NotifyPropertyChanged(node, "Color3", GetLocalHandleProperty(node, "Color3"));
                if (oldBrick != BrickColorPalette.Closest(color[0], color[1], color[2]).Number)
                    NotifyPropertyChanged(node, "Color", GetLocalHandleProperty(node, "Color"));
                return DynValue.Nil;
            case "CFrame":
                if (!IsTypedValue(value, "CFrame") || !cframeComponents.TryGetValue(value.Table, out var frame) || !CFrameDirection.IsRigid(frame))
                    throw new ScriptRuntimeException("Expected a finite rigid CFrame.");
                if (data.Frame.SequenceEqual(frame)) return DynValue.Nil;
                data.Frame = [.. frame]; break;
            case "Sides":
                if (value.Type != DataType.Number || !double.IsFinite(value.Number) || Math.Truncate(value.Number) != value.Number)
                    throw new ScriptRuntimeException("Expected integer side count.");
                var sides = (int)Math.Clamp(value.Number, 3, 32);
                if (data.Sides == sides) return DynValue.Nil;
                data.Sides = sides; break;
            case "Size" when node.Type == "PyramidHandleAdornment":
            case "Length" or "Thickness":
                if (value.Type != DataType.Number || !double.IsFinite(value.Number) || value.Number < 0 || value.Number > float.MaxValue)
                    throw new ScriptRuntimeException("Expected finite nonnegative dimension.");
                var d = (float)value.Number;
                if ((name == "Size" ? data.PyramidSize : name == "Length" ? data.Length : data.Thickness) == d) return DynValue.Nil;
                if (name == "Size") data.PyramidSize = d; else if (name == "Length") data.Length = d; else data.Thickness = d; break;
            case "Scale":
                if (!TryReadVector3(value, out var scale)) throw new ScriptRuntimeException("Expected finite Vector3.");
                float[] nextScale = [scale.X, scale.Y, scale.Z];
                if (data.WireframeScale.SequenceEqual(nextScale)) return DynValue.Nil;
                data.WireframeScale = nextScale; break;
            case "Size" or "SizeRelativeOffset":
                if (!TryReadVector3(value, out var vector)) throw new ScriptRuntimeException("Expected finite Vector3.");
                if (name == "Size" && (vector.X < 0 || vector.Y < 0 || vector.Z < 0)) throw new ScriptRuntimeException("Handle size must be nonnegative.");
                float[] values = [vector.X, vector.Y, vector.Z];
                if ((name == "Size" ? data.Size : data.SizeRelativeOffset).SequenceEqual(values)) return DynValue.Nil;
                if (name == "Size") data.Size = values; else data.SizeRelativeOffset = values; break;
            case "Height" or "InnerRadius" or "Angle":
                if (value.Type != DataType.Number || !double.IsFinite(value.Number) || value.Number < 0 || value.Number > float.MaxValue)
                    throw new ScriptRuntimeException("Invalid handle geometry number.");
                var dimension = (float)(name == "Angle" ? Math.Min(value.Number, 360) : value.Number);
                if ((name == "Height" ? data.Height : name == "InnerRadius" ? data.InnerRadius : data.Angle) == dimension) return DynValue.Nil;
                if (name == "Height") data.Height = dimension; else if (name == "InnerRadius") data.InnerRadius = dimension; else data.Angle = dimension; break;
            case "Hollow":
                if (value.Type != DataType.Boolean) throw new ScriptRuntimeException("Expected boolean.");
                if (data.Hollow == value.Boolean) return DynValue.Nil;
                data.Hollow = value.Boolean; break;
            case "Radius" or "Transparency":
                if (value.Type != DataType.Number || !double.IsFinite(value.Number) || name == "Radius" && (value.Number < 0 || value.Number > float.MaxValue))
                    throw new ScriptRuntimeException("Invalid handle geometry number.");
                var number = (float)(name == "Transparency" ? Math.Clamp(value.Number, 0, 1) : value.Number);
                if ((name == "Transparency" ? data.Transparency : data.Radius) == number) return DynValue.Nil;
                if (name == "Transparency") data.Transparency = number; else data.Radius = number; break;
            case "ZIndex":
                if (value.Type != DataType.Number || !double.IsFinite(value.Number) || Math.Truncate(value.Number) != value.Number)
                    throw new ScriptRuntimeException("Expected integer draw order.");
                var z = (int)Math.Clamp(value.Number, -1, 10);
                if (data.ZIndex == z) return DynValue.Nil;
                data.ZIndex = z; break;
            case "Visible" or "AlwaysOnTop" or "DoubleSided":
                if (value.Type != DataType.Boolean) throw new ScriptRuntimeException("Expected boolean.");
                var old = name == "Visible" ? data.Visible : name == "AlwaysOnTop" ? data.AlwaysOnTop : data.DoubleSided;
                if (old == value.Boolean) return DynValue.Nil;
                if (name == "Visible") data.Visible = value.Boolean; else if (name == "AlwaysOnTop") data.AlwaysOnTop = value.Boolean; else data.DoubleSided = value.Boolean; break;
            case "Shading" or "AdornCullingMode":
                if (value.Type != DataType.String || !(name == "Shading" ? LocalHandleAdornmentData.Shadings : LocalHandleAdornmentData.CullingModes).Contains(value.String))
                    throw new ScriptRuntimeException("Expected handle rendering enum.");
                if ((name == "Shading" ? data.Shading : data.AdornCullingMode) == value.String) return DynValue.Nil;
                if (name == "Shading") data.Shading = value.String; else data.AdornCullingMode = value.String; break;
            default: throw new ScriptRuntimeException("Unknown handle property.");
        }
        node.LocalHandleAdornment = data;
        NotifyPropertyChanged(node, name, GetLocalHandleProperty(node, name));
        return DynValue.Nil;
    }
}

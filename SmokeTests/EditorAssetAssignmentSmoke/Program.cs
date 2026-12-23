using BullerStudio.Services;

var source = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "../../../../../MainWindow.xaml.cs"));
void Check(bool valid, string message) { if (!valid) throw new Exception(message); }
Check(source.Contains("EditorAssetAssignment.ResolveProperty(selected.Type, asset.Type, propertyOverride)"), "Asset menu does not validate the current target and format");
Check(source.Contains("else if (property == \"Video\") selected.Video = "), "VideoFrame asset assignment does not set Video");
Check(EditorAssetAssignment.ResolveProperty("VideoFrame", "MP4") == "Video", "VideoFrame MP4");
Check(EditorAssetAssignment.ResolveProperty("VideoFrame", "png") is null, "Reject image for video");
Check(EditorAssetAssignment.ResolveProperty("Part", "png", "HoverImage") is null, "Stale image button menu must not set Part.Asset");
Check(EditorAssetAssignment.ResolveProperty("ImageButton", "mp4", "HoverImage") is null, "Reject wrong format override");
Check(EditorAssetAssignment.ResolveProperty("ImageButton", "jpg", "HoverImage") == "HoverImage", "ImageButton hover");
Check(EditorAssetAssignment.ResolveProperty("SurfaceAppearance", "png", "NormalMap") == "NormalMap", "SurfaceAppearance normal");
Check(EditorAssetAssignment.ResolveProperty("Decal", "png", "NormalMap") is null, "Reject stale surface map");
Check(EditorAssetAssignment.ResolveProperty("Sound", "wav") == "Asset", "Preserve sound");
Check(EditorAssetAssignment.ResolveProperty("MeshPart", "glb") == "MeshId", "Preserve mesh");
Console.WriteLine("Editor asset assignment passed.");

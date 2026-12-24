using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using System.Windows.Media.Imaging;
using System.Windows.Media.Effects;
using System.IO;
using System.Security.Cryptography;
using HelixToolkit.Wpf.SharpDX;
using HelixToolkit.SharpDX.Core;
using BullerStudio.Models;
using SharpDX;

namespace BullerStudio.Services;

public sealed class SceneRenderService
{
    private readonly Viewport3DX viewport;
    private readonly bool showAttachmentGizmos;
    private readonly DefaultEffectsManager effectsManager = new();
    private readonly AmbientLight3D ambientLight = new() { Color = Colors.Gray };
    private readonly DirectionalLight3D sunLight = new() { Color = Colors.White, Direction = new Vector3D(-.5, -1, -.7) };
    private readonly Dictionary<string, MeshGeometryModel3D> visuals = new(StringComparer.Ordinal);
    private readonly Dictionary<string, MeshGeometryModel3D> highlightFills = new(StringComparer.Ordinal);
    private readonly Dictionary<string, (MeshGeometryModel3D? Surface, MeshGeometryModel3D? Outline)> selectionBoxVisuals = new(StringComparer.Ordinal);
    private readonly Dictionary<string, (MeshGeometryModel3D? Surface, MeshGeometryModel3D? Outline)> selectionSphereVisuals = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Element3D> handleAdornmentVisuals = new(StringComparer.Ordinal);
    private readonly Dictionary<string, MeshGeometryModel3D> forceFieldVisuals = new(StringComparer.Ordinal);
    private readonly Dictionary<string, (MeshGeometryModel3D Outer, MeshGeometryModel3D? Inner)> particleEffectVisuals = new(StringComparer.Ordinal);
    private readonly Dictionary<string, float> particleEffectTimes = new(StringComparer.Ordinal);
    private readonly Dictionary<string, List<ParticleBurst>> particleBursts = new(StringComparer.Ordinal);
    private readonly Dictionary<string, int> particleClearVersions = new(StringComparer.Ordinal);
    private readonly Dictionary<string, float> particleClearTimes = new(StringComparer.Ordinal);
    private readonly Dictionary<string, float> particleDisabledTimes = new(StringComparer.Ordinal);
    private readonly Dictionary<string, bool> particleWasEnabled = new(StringComparer.Ordinal);
    private readonly Dictionary<string, (DateTime Modified, TextureModel? Texture)> particleTextures = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, OutLineMeshGeometryModel3D> beamVisuals = new(StringComparer.Ordinal);
    private readonly Dictionary<string, BeamState> beamStates = new(StringComparer.Ordinal);
    private readonly Dictionary<string, MeshGeometryModel3D> trailVisuals = new(StringComparer.Ordinal);
    private readonly Dictionary<string, List<TrailSample>> trailSamples = new(StringComparer.Ordinal);
    private readonly Dictionary<string, float> trailTimes = new(StringComparer.Ordinal);
    private readonly Dictionary<string, int> trailClearVersions = new(StringComparer.Ordinal);
    private readonly Dictionary<string, bool> trailWasEnabled = new(StringComparer.Ordinal);
    private readonly Dictionary<string, (string Attachment0, string Attachment1)> trailReferences = new(StringComparer.Ordinal);
    private readonly Dictionary<string, SceneNode> highlightSources = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> renderedAssetSources = new(StringComparer.Ordinal);
    private readonly Dictionary<string, GltfMeshReader.MaterialFactors> gltfMaterialFactors = new(StringComparer.Ordinal);
    private Dictionary<string, string> bodyColorOverrides = new(StringComparer.Ordinal);
    private readonly Dictionary<string, (TextureModel Texture, MemoryStream Stream)> packedSurfaceMapCache = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, (TextureModel Texture, MemoryStream Stream)> embeddedGltfTextureCache = new(StringComparer.Ordinal);
    private readonly List<Light3D> objectLights = [];
    private readonly List<(MeshGeometryModel3D Model, Vector3 Direction, float Pitch, float Yaw)> skyboxVisuals = [];
    private readonly List<MeshGeometryModel3D> cloudVisuals = [];
    private Point3D? lastFogCameraPosition;
    private string? lastFogColor;
    private float lastFogStart = float.NaN;
    private float lastFogEnd = float.NaN;
    private SceneNode cameraNode;
    private GameProject? activeProject;
    private string? selectedId;
    private readonly HashSet<string> selectedIds = new(StringComparer.Ordinal);
    private float orbitYaw = 35;
    private float orbitPitch = -24;
    private float orbitDistance = 12;
    private bool hasBeamNodes;
    private bool hasTrailNodes;
    private bool hasVisibleForceFields;
    private bool hasSelectionAdornments;
    private bool hasParticleEffects;

    private sealed record BeamState(Point3D Start, Point3D End, float Width0, float Width1, string Color, float Transparency);
    private sealed record ParticleBurst(float StartedAt, int Count);

    public SceneRenderService(Viewport3DX viewport, SceneNode cameraNode, bool showAttachmentGizmos = false)
    {
        this.viewport = viewport;
        this.cameraNode = cameraNode;
        this.showAttachmentGizmos = showAttachmentGizmos;
        viewport.EffectsManager = effectsManager;
        viewport.Camera = new HelixToolkit.Wpf.SharpDX.PerspectiveCamera { Position = new Point3D(0, 0, 0), LookDirection = new Vector3D(0, 0, -1), UpDirection = new Vector3D(0, 1, 0), FieldOfView = cameraNode.FieldOfView };
        viewport.Items.Add(ambientLight);
        viewport.Items.Add(sunLight);
        viewport.IsShadowMappingEnabled = true;
        viewport.Items.Add(new ShadowMap3D { Resolution = new System.Windows.Size(2048, 2048), AutoCoverCompleteScene = true, IsSceneDynamic = true });
        UpdateCamera();
    }

    public IReadOnlyDictionary<string, MeshGeometryModel3D> Visuals => visuals;
    public IReadOnlyDictionary<string, OutLineMeshGeometryModel3D> BeamVisuals => beamVisuals;
    public IReadOnlyDictionary<string, MeshGeometryModel3D> HighlightFills => highlightFills;
    public IReadOnlyDictionary<string, (MeshGeometryModel3D? Surface, MeshGeometryModel3D? Outline)> SelectionBoxVisuals => selectionBoxVisuals;
    public IReadOnlyDictionary<string, (MeshGeometryModel3D? Surface, MeshGeometryModel3D? Outline)> SelectionSphereVisuals => selectionSphereVisuals;
    public float CameraYaw => orbitYaw;

    public void SetSelection(string? selectedId)
    {
        SetSelections(selectedId is null ? [] : [selectedId], selectedId);
    }

    public void SetSelections(IEnumerable<string> selectionIds, string? primaryId = null)
    {
        var nextSelectionIds = selectionIds.ToArray();
        selectedIds.Clear();
        selectedIds.UnionWith(nextSelectionIds);
        this.selectedId = primaryId is not null && selectedIds.Contains(primaryId) ? primaryId : selectedIds.LastOrDefault();
        SceneNode[] workspaceNodes = activeProject is null ? [] : GameProjectStore.Flatten(activeProject.Workspace.Children).ToArray();
        var selectedNodes = workspaceNodes.Where(node => selectedIds.Contains(node.Id)).ToArray();
        var selectedParts = selectedNodes.Where(node => node.Type == "Model")
            .SelectMany(node => GameProjectStore.Flatten(node.Children)).Where(IsRenderable)
            .Select(node => node.Id).ToHashSet(StringComparer.Ordinal);
        foreach (var node in selectedNodes.Where(node => node.Type is "SelectionBox" or "SelectionSphere"))
        {
            var adornee = workspaceNodes.FirstOrDefault(candidate => candidate.Id == node.Adornee);
            if (adornee?.Type == "Model") selectedParts.UnionWith(GameProjectStore.Flatten(adornee.Children).Where(SceneNodeTypes.IsBasePart).Select(part => part.Id));
            else if (adornee is not null) selectedParts.Add(adornee.Id);
        }
        foreach (var entry in visuals)
        {
            if (entry.Value is not OutLineMeshGeometryModel3D visual) continue;
            var isSelected = selectedIds.Contains(entry.Key) || selectedParts.Contains(entry.Key)
                || selectedNodes.Any(node => node.Type == "Highlight" && highlightSources.TryGetValue(entry.Key, out var selectedHighlight) && selectedHighlight.Id == node.Id);
            highlightSources.TryGetValue(entry.Key, out var highlight);
            visual.EnableOutline = isSelected || highlight is not null && highlight.Enabled && highlight.OutlineTransparency < 1;
            visual.OutlineColor = isSelected ? Colors.Orange : highlight is null
                ? Colors.Orange : ParseHighlightColor(highlight.OutlineColor, highlight.OutlineTransparency, Colors.White);
        }
        foreach (var (id, beam) in beamVisuals)
        {
            beam.EnableOutline = selectedIds.Contains(id);
            beam.OutlineColor = Colors.Orange;
        }
    }

    public void Refresh(GameProject project)
    {
        if (!ReferenceEquals(activeProject, project))
        {
            particleEffectTimes.Clear();
            particleBursts.Clear();
            particleClearVersions.Clear();
            particleClearTimes.Clear();
            particleDisabledTimes.Clear();
            particleWasEnabled.Clear();
            particleTextures.Clear();
            trailSamples.Clear();
            trailTimes.Clear();
            trailClearVersions.Clear();
            trailWasEnabled.Clear();
            trailReferences.Clear();
        }
        activeProject = project;
        bodyColorOverrides = BodyColorsService.BuildOverrides(project.Workspace);
        var currentCamera = project.Workspace.Children.First(node => node.Type == "Camera");
        if (!ReferenceEquals(cameraNode, currentCamera))
        {
            cameraNode = currentCamera;
            orbitYaw = cameraNode.Rotation[1];
            orbitPitch = cameraNode.Rotation[0];
        }
        foreach (var visual in visuals.Values) viewport.Items.Remove(visual);
        foreach (var fill in highlightFills.Values) viewport.Items.Remove(fill);
        foreach (var shield in forceFieldVisuals.Values) viewport.Items.Remove(shield);
        foreach (var (outer, inner) in particleEffectVisuals.Values)
        {
            viewport.Items.Remove(outer);
            if (inner is not null) viewport.Items.Remove(inner);
        }
        visuals.Clear();
        gltfMaterialFactors.Clear();
        highlightFills.Clear();
        foreach (var (surface, outline) in selectionBoxVisuals.Values)
        {
            if (surface is not null) viewport.Items.Remove(surface);
            if (outline is not null) viewport.Items.Remove(outline);
        }
        selectionBoxVisuals.Clear();
        foreach (var (surface, outline) in selectionSphereVisuals.Values)
        {
            if (surface is not null) viewport.Items.Remove(surface);
            if (outline is not null) viewport.Items.Remove(outline);
        }
        selectionSphereVisuals.Clear();
        foreach (var visual in handleAdornmentVisuals.Values) viewport.Items.Remove(visual);
        handleAdornmentVisuals.Clear();
        forceFieldVisuals.Clear();
        particleEffectVisuals.Clear();
        highlightSources.Clear();
        renderedAssetSources.Clear();
        foreach (var beam in beamVisuals.Values) viewport.Items.Remove(beam);
        beamVisuals.Clear();
        beamStates.Clear();
        foreach (var visual in trailVisuals.Values) viewport.Items.Remove(visual);
        trailVisuals.Clear();
        viewport.IsShadowMappingEnabled = project.Settings.Shadows;
        RefreshLighting(project.Lighting);
        RefreshPostEffects(project);
        foreach (var node in GameProjectStore.Flatten(project.Workspace.Children).Where(node => IsRenderable(node) && (node.Type is not ("Decal" or "Texture" or "Attachment" or "Bone") || FindPartParent(project, node) is not null)))
        {
            var model = CreateVisual(node, project);
            visuals[node.Id] = model;
            viewport.Items.Add(model);
        }
        RefreshObjectLights(project);
        RefreshBeams(project);
        RefreshTrails(project);
        RefreshHighlights(project);
        RefreshSelectionAdornments(project);
        RefreshForceFields(project);
        RefreshParticleEffects(project);
        RefreshSkybox(project.Workspace, project);
        RefreshClouds(project);
        UpdateCamera(project);
        SetSelections(selectedIds, selectedId);
    }

    public void UpdateNode(SceneNode node, GameProject project)
    {
        if (SceneNodeTypes.IsSpecialMesh(node) && FindPartParent(project, node) is { Type: "Part" } meshParent)
        {
            UpdateNode(meshParent, project);
            return;
        }
        if (node.Type == "BodyColors")
        {
            var affectedPartIds = bodyColorOverrides.Keys.ToHashSet(StringComparer.Ordinal);
            bodyColorOverrides = BodyColorsService.BuildOverrides(project.Workspace);
            affectedPartIds.UnionWith(bodyColorOverrides.Keys);
            var partsById = GameProjectStore.Flatten(project.Workspace.Children)
                .Where(SceneNodeTypes.IsBasePart).ToDictionary(part => part.Id, StringComparer.Ordinal);
            foreach (var partId in affectedPartIds)
            {
                if (!partsById.TryGetValue(partId, out var part) || !visuals.TryGetValue(partId, out var visual)) continue;
                visual.Material = MakeMaterial(part);
                if (part.Type == "MeshPart") ApplyMeshPartMaterials(visual, part, project);
            }
            return;
        }
        if (SceneNodeTypes.IsSurfaceAppearance(node))
        {
            if (FindPartParent(project, node) is { Type: "MeshPart" } meshPart && visuals.TryGetValue(meshPart.Id, out var meshVisual))
            {
                meshVisual.Material = MakeMaterial(meshPart);
                ApplySurfaceAppearance(meshVisual, meshPart, project);
                renderedAssetSources[meshPart.Id] = GetAssetSource(meshPart, project);
            }
            return;
        }
        if (SceneNodeTypes.IsPostEffectClass(node))
        {
            if (node.Type == "BlurEffect") RefreshPostEffects(project);
            else Refresh(project);
            return;
        }
        if (node.Type is "Lighting" or "Sky" or "Atmosphere" or "Clouds")
        {
            Refresh(project);
            return;
        }
        if (node.Type == "Model")
        {
            if (highlightFills.Count > 0) RefreshHighlights(project);
            if (hasSelectionAdornments && AffectsSelectionAdornment(node, project)) RefreshSelectionAdornments(project);
            if (hasBeamNodes) RefreshBeams(project);
            if (hasTrailNodes) RefreshTrails(project);
            if (hasVisibleForceFields) RefreshForceFields(project);
            if (hasParticleEffects) RefreshParticleEffects(project);
            if (showAttachmentGizmos)
                foreach (var attachment in GameProjectStore.Flatten(node.Children).Where(SceneNodeTypes.IsAttachment))
                    UpdateAttachmentVisual(attachment, project);
        }
        if (SceneNodeTypes.IsAttachment(node))
        {
            if (showAttachmentGizmos) UpdateAttachmentVisual(node, project);
            if (showAttachmentGizmos)
                foreach (var childAttachment in GameProjectStore.Flatten(node.Children).Where(SceneNodeTypes.IsAttachment))
                    UpdateAttachmentVisual(childAttachment, project);
            RefreshBeams(project);
            if (hasTrailNodes) RefreshTrails(project);
            if (hasParticleEffects) RefreshParticleEffects(project);
        SetSelections(selectedIds, selectedId);
            return;
        }
        if (node.Type == "Beam")
        {
            RefreshBeams(project);
        SetSelections(selectedIds, selectedId);
            return;
        }
        if (node.Type == "Trail")
        {
            RefreshTrails(project);
            return;
        }
        if (SceneNodeTypes.IsLight(node) || SceneNodeTypes.IsBasePart(node) && node.Children.Any(SceneNodeTypes.IsLight)) RefreshObjectLights(project);
        if (node.Type == "Highlight")
        {
            RefreshHighlights(project);
        SetSelections(selectedIds, selectedId);
            return;
        }
        if (node.Type is "SelectionBox" or "SelectionSphere" || LocalHandleAdornmentData.IsLocalAdornment(node))
        {
            RefreshSelectionAdornments(project);
            return;
        }
        if (node.Type == "ForceField")
        {
            RefreshForceFields(project);
            return;
        }
        if (SceneNodeTypes.IsParticleEffect(node))
        {
            RefreshParticleEffects(project);
            return;
        }
        if (node.Type == "Explosion")
        {
            if (visuals.Remove(node.Id, out var oldExplosion)) viewport.Items.Remove(oldExplosion);
            if (GameProjectStore.Flatten(project.Workspace.Children).Any(item => item.Id == node.Id))
            {
                var explosionVisual = CreateVisual(node, project);
                visuals[node.Id] = explosionVisual;
                viewport.Items.Add(explosionVisual);
        SetSelections(selectedIds, selectedId);
            }
            return;
        }
        if (node.Type is "Decal" or "Texture" && FindPartParent(project, node) is null) return;
        if (!IsRenderable(node) || !GameProjectStore.Flatten(project.Workspace.Children).Any(item => item.Id == node.Id)) return;
        var assetSource = GetAssetSource(node, project);
        var refreshSelection = false;
        if (visuals.TryGetValue(node.Id, out var existingModel)
            && (!renderedAssetSources.TryGetValue(node.Id, out var renderedAssetSource)
                || !string.Equals(renderedAssetSource, assetSource, StringComparison.OrdinalIgnoreCase)))
        {
            viewport.Items.Remove(existingModel);
            visuals.Remove(node.Id);
            renderedAssetSources.Remove(node.Id);
            refreshSelection = true;
        }
        if (!visuals.TryGetValue(node.Id, out var model))
        {
            model = CreateVisual(node, project);
            visuals[node.Id] = model;
            viewport.Items.Add(model);
            refreshSelection = true;
        }
        model.Transform = TransformForVisual(node, project);
        model.IsThrowingShadow = node.Type is not ("Decal" or "Texture") && node.CastShadow;
        model.IsTransparent = node.Type is ("ImageLabel" or "Decal" or "Texture" or "Explosion")
            || EffectiveTransparency(node) > 0
            || gltfMaterialFactors.TryGetValue(node.Id, out var gltfFactors) && gltfFactors.AlphaMode is "BLEND" or "MASK";
        if (node.Type is "Decal" or "Texture" or "ImageLabel")
            model.Visibility = node.Visible && (node.Type is not ("Decal" or "Texture") || model.Material is PhongMaterial { DiffuseMap: not null })
                ? System.Windows.Visibility.Visible : System.Windows.Visibility.Collapsed;
        if (node.Type is not ("ImageLabel" or "Decal" or "Texture") && !(node.Type == "Part" && !string.IsNullOrWhiteSpace(node.Texture))) model.Material = MakeMaterial(node);
        if (node.Type == "Part" && node.Children.FirstOrDefault(SceneNodeTypes.IsSpecialMesh) is { } updatedSpecialMesh)
            ApplySpecialMeshVertexColor(model, updatedSpecialMesh);
        if (node.Type == "MeshPart")
        {
            ApplyMeshPartMaterials(model, node, project);
        }
        if (SceneNodeTypes.IsBasePart(node))
        {
            if (hasSelectionAdornments && AffectsSelectionAdornment(node, project)) RefreshSelectionAdornments(project);
            if (hasBeamNodes) RefreshBeams(project);
            if (hasTrailNodes) RefreshTrails(project);
            if (hasVisibleForceFields) RefreshForceFields(project);
            if (hasParticleEffects) RefreshParticleEffects(project);
            if (showAttachmentGizmos)
                foreach (var attachment in node.Children.Where(SceneNodeTypes.IsAttachment))
                    UpdateAttachmentVisual(attachment, project);
            foreach (var decal in node.Children.Where(child => child.Type is "Decal" or "Texture")) UpdateNode(decal, project);
            if (highlightFills.TryGetValue(node.Id, out var fill))
            {
                fill.Geometry = model.Geometry;
                fill.Transform = HighlightTransformFor(node);
            }
        }
        if (refreshSelection) SetSelections(selectedIds, selectedId);
        UpdateCamera(project);
    }

    private void RefreshPostEffects(GameProject project)
    {
        var camera = project.Workspace.Children.FirstOrDefault(node => node.Type == "Camera");
        var blur = project.Lighting.Children.Concat(camera?.Children ?? [])
            .Where(node => node.Type == "BlurEffect" && node.Enabled)
            .OrderByDescending(node => node.EffectSize)
            .FirstOrDefault();
        viewport.Effect = blur is null || blur.EffectSize <= 0
            ? null
            : new BlurEffect { Radius = Math.Clamp(blur.EffectSize, 0, 56) };
    }

    private void ApplySurfaceAppearance(MeshGeometryModel3D visual, SceneNode meshPart, GameProject project)
    {
        var appearance = meshPart.Children.FirstOrDefault(SceneNodeTypes.IsSurfaceAppearance);
        if (appearance is null) return;
        var appearanceTint = ParseColor(appearance.SurfaceAppearanceColor);
        var partTint = ParseColor(bodyColorOverrides.GetValueOrDefault(meshPart.Id, meshPart.Color));
        var correctedTint = ApplyColorCorrection(System.Windows.Media.Color.FromRgb(
            (byte)(appearanceTint.R * partTint.R / 255),
            (byte)(appearanceTint.G * partTint.G / 255),
            (byte)(appearanceTint.B * partTint.B / 255)));
        var albedoColor = new Color4(
            correctedTint.R / 255f,
            correctedTint.G / 255f,
            correctedTint.B / 255f,
            1 - EffectiveTransparency(meshPart));
        var material = new PBRMaterial
        {
            AlbedoColor = albedoColor,
            RoughnessFactor = 1,
            MetallicFactor = 0,
            EmissiveColor = new Color4(0, 0, 0, 1)
        };
        var colorMap = ResolveAsset(project, appearance.SurfaceAppearanceColorMap);
        if (File.Exists(colorMap))
        {
            try
            {
                ValidateImageFile(colorMap);
                material.AlbedoMap = TextureModel.Create(colorMap);
                material.RenderAlbedoMap = true;
            }
            catch { }
        }
        var normalMap = ResolveAsset(project, appearance.SurfaceAppearanceNormalMap);
        if (File.Exists(normalMap))
        {
            try
            {
                ValidateImageFile(normalMap);
                material.NormalMap = TextureModel.Create(normalMap);
                material.RenderNormalMap = true;
            }
            catch { }
        }
        var roughnessMap = ResolveAsset(project, appearance.SurfaceAppearanceRoughnessMap);
        var metalnessMap = ResolveAsset(project, appearance.SurfaceAppearanceMetalnessMap);
        if (GetPackedSurfaceMap(roughnessMap, metalnessMap) is { } packedMap)
        {
            material.RoughnessMetallicMap = packedMap;
            material.AmbientOcculsionMap = packedMap;
            material.MetallicFactor = string.IsNullOrEmpty(metalnessMap) ? 0 : 1;
            material.RenderRoughnessMetallicMap = true;
            material.RenderAmbientOcclusionMap = true;
        }
        var emissiveMask = ResolveAsset(project, appearance.SurfaceAppearanceEmissiveMask);
        if (File.Exists(emissiveMask))
        {
            try
            {
                ValidateImageFile(emissiveMask);
                var emissiveTint = ParseColor(appearance.SurfaceAppearanceEmissiveTint);
                var emissiveStrength = Math.Clamp(appearance.SurfaceAppearanceEmissiveStrength, 0, 100);
                var correctedEmissiveTint = ApplyColorCorrection(emissiveTint);
                material.EmissiveMap = TextureModel.Create(emissiveMask);
                material.RenderEmissiveMap = true;
                material.EmissiveColor = new Color4(
                    correctedEmissiveTint.R / 255f * emissiveStrength,
                    correctedEmissiveTint.G / 255f * emissiveStrength,
                    correctedEmissiveTint.B / 255f * emissiveStrength,
                    1);
            }
            catch { }
        }
        visual.Material = material;
    }

    private void ApplyMeshPartMaterials(MeshGeometryModel3D visual, SceneNode meshPart, GameProject project)
    {
        if (meshPart.Children.Any(SceneNodeTypes.IsSurfaceAppearance)) ApplySurfaceAppearance(visual, meshPart, project);
        else if (gltfMaterialFactors.TryGetValue(meshPart.Id, out var factors)) ApplyGltfMaterial(visual, meshPart, factors, project);
        ApplyMeshPartTexture(visual, meshPart, project);
    }

    private void ApplyGltfMaterial(MeshGeometryModel3D visual, SceneNode meshPart, GltfMeshReader.MaterialFactors factors, GameProject project)
    {
        var partTint = ParseColor(bodyColorOverrides.GetValueOrDefault(meshPart.Id, meshPart.Color));
        var baseColor = ApplyColorCorrection(System.Windows.Media.Color.FromRgb(
            (byte)Math.Clamp(partTint.R * factors.Red, 0, 255),
            (byte)Math.Clamp(partTint.G * factors.Green, 0, 255),
            (byte)Math.Clamp(partTint.B * factors.Blue, 0, 255)));
        var baseColorPath = ResolveAsset(project, factors.BaseColorTexture);
        var baseColorMap = factors.AlphaMode == "MASK"
            ? LoadMaskedGltfTexture(factors.BaseColorTextureData, baseColorPath, factors.Alpha, factors.AlphaCutoff)
            : LoadGltfTexture(factors.BaseColorTextureData, baseColorPath);
        var material = new PBRMaterial
        {
            AlbedoColor = new Color4(baseColor.R / 255f, baseColor.G / 255f, baseColor.B / 255f,
                (factors.AlphaMode switch
                {
                    "BLEND" => factors.Alpha,
                    "MASK" when baseColorMap is not null => 1,
                    "MASK" => factors.Alpha >= factors.AlphaCutoff ? 1 : 0,
                    _ => 1
                }) * (1 - EffectiveTransparency(meshPart))),
            MetallicFactor = factors.Metallic,
            RoughnessFactor = factors.Roughness,
            EmissiveColor = GetGltfEmissiveColor(factors)
        };
        material.AlbedoMap = baseColorMap;
        material.RenderAlbedoMap = material.AlbedoMap is not null;
        material.NormalMap = LoadGltfTexture(factors.NormalTextureData, ResolveAsset(project, factors.NormalTexture));
        material.RenderNormalMap = material.NormalMap is not null;
        material.RoughnessMetallicMap = LoadGltfTexture(factors.MetallicRoughnessTextureData, ResolveAsset(project, factors.MetallicRoughnessTexture));
        material.RenderRoughnessMetallicMap = material.RoughnessMetallicMap is not null;
        material.EmissiveMap = LoadGltfTexture(factors.EmissiveTextureData, ResolveAsset(project, factors.EmissiveTexture));
        material.RenderEmissiveMap = material.EmissiveMap is not null;
        visual.Material = material;
    }

    private TextureModel? LoadGltfTexture(byte[]? embeddedData, string externalPath)
    {
        try
        {
            if (embeddedData is { Length: > 0 })
            {
                var cacheKey = Convert.ToHexString(SHA256.HashData(embeddedData));
                if (embeddedGltfTextureCache.TryGetValue(cacheKey, out var cached)) return cached.Texture;
                var stream = new MemoryStream(embeddedData, writable: false);
                try
                {
                    var texture = TextureModel.Create(stream);
                    embeddedGltfTextureCache[cacheKey] = (texture, stream);
                    return texture;
                }
                catch
                {
                    stream.Dispose();
                    return null;
                }
            }
            if (string.IsNullOrEmpty(externalPath) || !File.Exists(externalPath)) return null;
            ValidateImageFile(externalPath);
            return TextureModel.Create(externalPath);
        }
        catch { return null; }
    }

    private TextureModel? LoadMaskedGltfTexture(byte[]? embeddedData, string externalPath, float factorAlpha, float cutoff)
    {
        try
        {
            byte[] source;
            if (embeddedData is { Length: > 0 }) source = embeddedData;
            else
            {
                if (string.IsNullOrEmpty(externalPath) || !File.Exists(externalPath)) return null;
                ValidateImageFile(externalPath);
                source = File.ReadAllBytes(externalPath);
            }
            using var input = new MemoryStream(source, writable: false);
            var decoder = BitmapDecoder.Create(input, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
            if (decoder.Frames.Count == 0) return null;
            var converted = new FormatConvertedBitmap(decoder.Frames[0], PixelFormats.Bgra32, null, 0);
            var pixels = new byte[converted.PixelWidth * converted.PixelHeight * 4];
            converted.CopyPixels(pixels, converted.PixelWidth * 4, 0);
            for (var offset = 3; offset < pixels.Length; offset += 4)
                pixels[offset] = pixels[offset] / 255f * factorAlpha < cutoff ? (byte)0 : (byte)255;
            var bitmap = BitmapSource.Create(converted.PixelWidth, converted.PixelHeight, 96, 96, PixelFormats.Bgra32, null, pixels, converted.PixelWidth * 4);
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bitmap));
            using var output = new MemoryStream();
            encoder.Save(output);
            return LoadGltfTexture(output.ToArray(), string.Empty);
        }
        catch { return null; }
    }

    private Color4 GetGltfEmissiveColor(GltfMeshReader.MaterialFactors factors)
    {
        var tint = ApplyColorCorrection(System.Windows.Media.Color.FromRgb(
            (byte)Math.Clamp(factors.EmissiveRed * 255, 0, 255),
            (byte)Math.Clamp(factors.EmissiveGreen * 255, 0, 255),
            (byte)Math.Clamp(factors.EmissiveBlue * 255, 0, 255)));
        return new Color4(tint.R / 255f * factors.EmissiveStrength,
            tint.G / 255f * factors.EmissiveStrength,
            tint.B / 255f * factors.EmissiveStrength, 1);
    }

    private void ApplyMeshPartTexture(MeshGeometryModel3D visual, SceneNode meshPart, GameProject project)
    {
        if (string.IsNullOrWhiteSpace(meshPart.Texture)
            || meshPart.Children.Any(SceneNodeTypes.IsSurfaceAppearance)) return;
        LoadImageAsset(visual, ResolveTexture(project, meshPart.Texture), meshPart);
    }

    private TextureModel? GetPackedSurfaceMap(string roughnessPath, string metalnessPath)
    {
        var hasRoughness = File.Exists(roughnessPath);
        var hasMetalness = File.Exists(metalnessPath);
        if (!hasRoughness && !hasMetalness) return null;
        var roughnessModified = hasRoughness ? File.GetLastWriteTimeUtc(roughnessPath).Ticks : 0;
        var metalnessModified = hasMetalness ? File.GetLastWriteTimeUtc(metalnessPath).Ticks : 0;
        var cacheKey = $"{roughnessPath}|{roughnessModified}|{metalnessPath}|{metalnessModified}";
        if (packedSurfaceMapCache.TryGetValue(cacheKey, out var cached)) return cached.Texture;

        try
        {
            var roughness = hasRoughness ? ReadSurfaceMap(roughnessPath) : null;
            var metalness = hasMetalness ? ReadSurfaceMap(metalnessPath) : null;
            var width = Math.Clamp(Math.Max(roughness?.Width ?? 1, metalness?.Width ?? 1), 1, 2048);
            var height = Math.Clamp(Math.Max(roughness?.Height ?? 1, metalness?.Height ?? 1), 1, 2048);
            var pixels = new byte[width * height * 4];
            for (var y = 0; y < height; y++)
            for (var x = 0; x < width; x++)
            {
                var offset = (y * width + x) * 4;
                pixels[offset] = ReadSurfaceChannel(metalness, x, y, width, height, 0);
                pixels[offset + 1] = ReadSurfaceChannel(roughness, x, y, width, height, 255);
                pixels[offset + 2] = 255;
                pixels[offset + 3] = 255;
            }
            var bitmap = new WriteableBitmap(width, height, 96, 96, PixelFormats.Bgra32, null);
            bitmap.WritePixels(new Int32Rect(0, 0, width, height), pixels, width * 4, 0);
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bitmap));
            var stream = new MemoryStream();
            encoder.Save(stream);
            stream.Position = 0;
            var texture = TextureModel.Create(stream);
            packedSurfaceMapCache[cacheKey] = (texture, stream);
            return texture;
        }
        catch { return null; }
    }

    private static (int Width, int Height, byte[] Pixels)? ReadSurfaceMap(string path)
    {
        ValidateImageFile(path);
        using var stream = File.OpenRead(path);
        var decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
        var converted = new FormatConvertedBitmap(decoder.Frames[0], PixelFormats.Bgra32, null, 0);
        var pixels = new byte[converted.PixelWidth * converted.PixelHeight * 4];
        converted.CopyPixels(pixels, converted.PixelWidth * 4, 0);
        return (converted.PixelWidth, converted.PixelHeight, pixels);
    }

    private static byte ReadSurfaceChannel((int Width, int Height, byte[] Pixels)? image, int x, int y, int targetWidth, int targetHeight, byte fallback)
    {
        if (image is not { } source) return fallback;
        var sourceX = Math.Min(source.Width - 1, (int)((x + .5) * source.Width / targetWidth));
        var sourceY = Math.Min(source.Height - 1, (int)((y + .5) * source.Height / targetHeight));
        return source.Pixels[(sourceY * source.Width + sourceX) * 4 + 2];
    }

    public void SetCameraOrbit(float yawDelta, float pitchDelta, float zoomDelta = 0, GameProject? project = null)
    {
        orbitYaw += yawDelta;
        orbitPitch = Math.Clamp(orbitPitch + pitchDelta, -89, 89);
        if (cameraNode.CameraMode == "Custom")
        {
            cameraNode.Rotation[0] = orbitPitch;
            cameraNode.Rotation[1] = orbitYaw;
        }
        if (cameraNode.CameraMode == "Custom" && zoomDelta != 0)
        {
            var direction = LookDirection(cameraNode.Rotation[0], cameraNode.Rotation[1]);
            cameraNode.Position[0] -= direction.X * zoomDelta;
            cameraNode.Position[1] -= direction.Y * zoomDelta;
            cameraNode.Position[2] -= direction.Z * zoomDelta;
        }
        else
        {
            var minZoom = Math.Clamp(project?.StarterPlayer.CameraMinZoomDistance ?? 2, .5f, 1000);
            var maxZoom = Math.Clamp(project?.StarterPlayer.CameraMaxZoomDistance ?? 100, minZoom, 1000);
            orbitDistance = Math.Clamp(orbitDistance + zoomDelta, minZoom, maxZoom);
        }
        UpdateCamera(project);
    }

    public void MoveCamera(Vector3 direction, float amount, GameProject? project = null)
    {
        ApplyCameraInput(direction, amount, 0, 0, project);
    }

    public bool FocusOnSelection(SceneNode selection, GameProject? project = null)
    {
        if (selection.Type != "Model" && !SceneNodeTypes.IsBasePart(selection)) return false;
        var parts = SceneNodeTypes.IsBasePart(selection)
            ? new[] { selection }
            : GameProjectStore.Flatten(selection.Children).Where(SceneNodeTypes.IsBasePart).ToArray();
        var center = selection.Type == "Model" ? SceneModelService.GetPivot(selection) : (float[])selection.Position.Clone();
        var radius = parts.Length == 0 ? 1f : parts.Max(part =>
        {
            var offset = new Vector3(part.Position[0] - center[0], part.Position[1] - center[1], part.Position[2] - center[2]);
            var halfDiagonal = new Vector3(Math.Abs(part.Size[0]), Math.Abs(part.Size[1]), Math.Abs(part.Size[2])).Length() * .5f;
            return offset.Length() + halfDiagonal;
        });
        var fieldOfView = Math.Clamp(cameraNode.FieldOfView, 1, 120) * Math.PI / 180;
        var aspect = viewport.ActualHeight > 1 ? Math.Max(1, viewport.ActualWidth) / viewport.ActualHeight : 1;
        var limitingHalfAngle = Math.Atan(Math.Tan(fieldOfView / 2) * Math.Min(aspect, 1));
        var distance = Math.Clamp(radius / Math.Max(.01, Math.Sin(limitingHalfAngle)) * 1.2, 2, 100000);
        var pitch = cameraNode.CameraMode == "Subject" ? orbitPitch : cameraNode.Rotation[0];
        var yaw = cameraNode.CameraMode == "Subject" ? orbitYaw : cameraNode.Rotation[1];
        cameraNode.Rotation[0] = pitch;
        cameraNode.Rotation[1] = yaw;
        var direction = LookDirection(pitch, yaw);
        cameraNode.CameraMode = "Custom";
        cameraNode.Position = [
            center[0] - direction.X * (float)distance,
            center[1] - direction.Y * (float)distance,
            center[2] - direction.Z * (float)distance
        ];
        UpdateCamera(project);
        return true;
    }

    public void ApplyCameraInput(Vector3 direction, float amount, float yawDelta, float pitchDelta, GameProject? project = null)
    {
        if (cameraNode.CameraMode != "Custom") return;
        cameraNode.Rotation[1] += yawDelta;
        cameraNode.Rotation[0] = Math.Clamp(cameraNode.Rotation[0] + pitchDelta, -89, 89);
        orbitYaw = cameraNode.Rotation[1];
        orbitPitch = cameraNode.Rotation[0];
        var yaw = Degrees(cameraNode.Rotation[1]);
        var forward = LookDirection(cameraNode.Rotation[0], cameraNode.Rotation[1]);
        var right = new Vector3((float)Math.Cos(yaw), 0, (float)-Math.Sin(yaw));
        var movement = right * direction.X + new Vector3(0, direction.Y, 0) + forward * direction.Z;
        if (movement.LengthSquared() > 1) movement.Normalize();
        cameraNode.Position[0] += movement.X * amount;
        cameraNode.Position[1] += movement.Y * amount;
        cameraNode.Position[2] += movement.Z * amount;
        UpdateCamera(project);
    }

    public (System.Numerics.Vector3 Position, System.Numerics.Vector3 LookDirection, System.Numerics.Vector3 UpDirection)? GetRenderedCameraPose(SceneNode node)
    {
        if (!ReferenceEquals(node, cameraNode)
            || viewport.Camera is not HelixToolkit.Wpf.SharpDX.PerspectiveCamera camera) return null;
        return (new System.Numerics.Vector3((float)camera.Position.X, (float)camera.Position.Y, (float)camera.Position.Z),
            new System.Numerics.Vector3((float)camera.LookDirection.X, (float)camera.LookDirection.Y, (float)camera.LookDirection.Z),
            new System.Numerics.Vector3((float)camera.UpDirection.X, (float)camera.UpDirection.Y, (float)camera.UpDirection.Z));
    }

    public double? CaptureCameraNearPlane(SceneNode node)
    {
        if(!ReferenceEquals(node,cameraNode)||viewport.Camera is not HelixToolkit.Wpf.SharpDX.PerspectiveCamera camera||
            viewport.RenderContext is not { Camera: HelixToolkit.SharpDX.Core.Cameras.ProjectionCameraCore core }||
            !ReferenceEquals(core,camera.CameraInternal))return null;
        return core.NearPlaneDistance;
    }

    public (double Width,double Height,double Dpi)? CaptureCameraViewportSize(SceneNode node)
    {
        if (!ReferenceEquals(node, cameraNode)
            || viewport.Camera is not HelixToolkit.Wpf.SharpDX.PerspectiveCamera camera
            || viewport.RenderContext is not { Camera: { } renderedCamera } context
            || !ReferenceEquals(renderedCamera, camera.CameraInternal)) return null;
        context.Update();
        return (context.ActualWidth,context.ActualHeight,context.DpiScale);
    }

    public (System.Numerics.Vector2 Point, System.Numerics.Vector3 Position, System.Numerics.Vector3 LookDirection, double Width, double Height)?
        ProjectWorldToViewport(SceneNode node, System.Numerics.Vector3 worldPoint)
    {
        if (!ReferenceEquals(node, cameraNode)
            || viewport.Camera is not HelixToolkit.Wpf.SharpDX.PerspectiveCamera camera
            || viewport.RenderContext is not { Camera: { } renderedCamera } context
            || !ReferenceEquals(renderedCamera, camera.CameraInternal)
            || !double.IsFinite(context.DpiScale) || context.DpiScale <= 0
            || context.ActualWidth <= 0 || context.ActualHeight <= 0)
            return null;
        var point = context.Project(new Vector3(worldPoint.X, worldPoint.Y, worldPoint.Z));
        return (new System.Numerics.Vector2(point.X, point.Y),
            new System.Numerics.Vector3(renderedCamera.Position.X, renderedCamera.Position.Y, renderedCamera.Position.Z),
            new System.Numerics.Vector3(renderedCamera.LookDirection.X, renderedCamera.LookDirection.Y, renderedCamera.LookDirection.Z),
            context.ActualWidth / context.DpiScale, context.ActualHeight / context.DpiScale);
    }

    public (System.Numerics.Matrix4x4 ScreenViewProjection, System.Numerics.Vector3 Position, System.Numerics.Vector3 LookDirection,
        double DpiScale,double Width,double Height)? CaptureViewportRayFrame(SceneNode node)
    {
        if (!ReferenceEquals(node,cameraNode) || viewport.Camera is not HelixToolkit.Wpf.SharpDX.PerspectiveCamera camera
            || viewport.RenderContext is not { Camera: { } renderedCamera } context || !ReferenceEquals(renderedCamera,camera.CameraInternal)
            || !double.IsFinite(context.DpiScale) || context.DpiScale<=0 || context.ActualWidth<=0 || context.ActualHeight<=0)
            return null;
        ((IRenderMatrices)context).Update();
        if (!ReferenceEquals(context.Camera,renderedCamera) || !((IRenderMatrices)context).IsPerspective) return null;
        var m=context.ScreenViewProjectionMatrix;
        return (new System.Numerics.Matrix4x4(m.M11,m.M12,m.M13,m.M14,m.M21,m.M22,m.M23,m.M24,
            m.M31,m.M32,m.M33,m.M34,m.M41,m.M42,m.M43,m.M44),
            new System.Numerics.Vector3(renderedCamera.Position.X,renderedCamera.Position.Y,renderedCamera.Position.Z),
            new System.Numerics.Vector3(renderedCamera.LookDirection.X,renderedCamera.LookDirection.Y,renderedCamera.LookDirection.Z),
            context.DpiScale,context.ActualWidth,context.ActualHeight);
    }

    public void UpdateCamera(GameProject? project = null)
    {
        if (cameraNode.CameraMode != "Custom")
        {
            var minZoom = Math.Clamp(project?.StarterPlayer.CameraMinZoomDistance ?? 2, .5f, 1000);
            var maxZoom = Math.Clamp(project?.StarterPlayer.CameraMaxZoomDistance ?? 100, minZoom, 1000);
            orbitDistance = Math.Clamp(orbitDistance, minZoom, maxZoom);
        }
        if (viewport.Camera is not HelixToolkit.Wpf.SharpDX.PerspectiveCamera camera) return;
        camera.FieldOfView = cameraNode.FieldOfView;
        if (cameraNode.CameraMode == "Subject")
        {
            if (project is null) return;
            var subject = GameProjectStore.Flatten(project.Workspace.Children).FirstOrDefault(node => node.Id == cameraNode.Subject && SceneNodeTypes.IsBasePart(node));
            if (subject is not null)
            {
                var target = ToVector(subject.Position);
                var yaw = orbitYaw * Math.PI / 180;
                var pitch = orbitPitch * Math.PI / 180;
                var position = target + new Vector3((float)(orbitDistance * Math.Cos(pitch) * Math.Sin(yaw)), (float)(orbitDistance * Math.Sin(-pitch)), (float)(orbitDistance * Math.Cos(pitch) * Math.Cos(yaw)));
                camera.Position = new Point3D(position.X, position.Y, position.Z);
                var look = target - ToVector(camera.Position);
                camera.LookDirection = new Vector3D(look.X, look.Y, look.Z);
                camera.UpDirection = new Vector3D(0, 1, 0);
                UpdateSkybox(camera.Position);
                UpdateClouds(camera.Position);
                RefreshFogMaterials();
                if (activeProject is not null && hasParticleEffects) RefreshParticleEffects(activeProject);
                if (activeProject is not null && hasTrailNodes) RefreshTrails(activeProject);
            }
            return;
        }
        var rotation = cameraNode.Rotation;
        orbitYaw = rotation[1]; orbitPitch = rotation[0];
        if(!LocalMainCameraPoseMath.TryRenderPose(cameraNode,out var authoredPosition,out var direction,out var up))return;
        camera.Position = new Point3D(authoredPosition.X,authoredPosition.Y,authoredPosition.Z);
        camera.LookDirection = new Vector3D(direction.X,direction.Y,direction.Z);
        camera.UpDirection = new Vector3D(up.X,up.Y,up.Z);
        UpdateSkybox(camera.Position);
        UpdateClouds(camera.Position);
        RefreshFogMaterials();
        if (activeProject is not null && hasParticleEffects) RefreshParticleEffects(activeProject);
        if (activeProject is not null && hasTrailNodes) RefreshTrails(activeProject);
    }

    private MeshGeometryModel3D CreateVisual(SceneNode node, GameProject project)
    {
        var builder = new MeshBuilder();
        GltfMeshReader.MaterialFactors? importedMaterialFactors = null;
        var specialMesh = node.Type == "Part" ? node.Children.FirstOrDefault(SceneNodeTypes.IsSpecialMesh) : null;
        var specialMeshType = specialMesh is null ? null : specialMesh.Type switch
        {
            "BlockMesh" => "Brick",
            "CylinderMesh" => "Cylinder",
            "FileMesh" => "FileMesh",
            _ => specialMesh.SpecialMeshType
        };
        if (node.Type == "ImageLabel")
        {
            const float halfX = .5f; const float halfY = .5f;
            builder.AddQuad(new Vector3(-halfX, -halfY, 0), new Vector3(halfX, -halfY, 0), new Vector3(halfX, halfY, 0), new Vector3(-halfX, halfY, 0));
        }
        else if (node.Type is "Decal" or "Texture") AddDecalFace(builder, node.Face);
        else if (SceneNodeTypes.IsAttachment(node)) builder.AddSphere(Vector3.Zero, node.Type == "Bone" ? .06 : .09, 12, 8);
        else if (node.Type == "Explosion") builder.AddSphere(Vector3.Zero, node.ExplosionAge < 0 ? Math.Max(.1f, node.BlastRadius) : 2 + node.ExplosionAge * 6, 24, 16);
        else if (node.Type is "MeshPart" or "UnionOperation" && !string.IsNullOrWhiteSpace(node.Asset) && File.Exists(ResolveAsset(project, node.Asset)))
        {
            try
            {
                if(node.Type=="MeshPart"&&node.LocalObjFactory is not null)
                {
                    var mesh=LocalObjMeshFactory.ReadRegistered(project,LocalObjMeshFactory.AssetUri(node.Asset));
                    foreach(var triangle in mesh.Triangles)
                        builder.AddTriangle(new Vector3(triangle.A.X,triangle.A.Y,triangle.A.Z),
                            new Vector3(triangle.B.X,triangle.B.Y,triangle.B.Z),new Vector3(triangle.C.X,triangle.C.Y,triangle.C.Z));
                }
                else builder = ReadMeshAsset(ResolveAsset(project, node.Asset), project, out importedMaterialFactors);
            }
            catch { importedMaterialFactors = null; builder.AddBox(Vector3.Zero, 1, 1, 1); }
        }
        else if (specialMesh is not null && specialMeshType == "FileMesh" && !string.IsNullOrWhiteSpace(specialMesh.Asset) && File.Exists(ResolveAsset(project, specialMesh.Asset)))
        {
            try { builder = ReadMeshAsset(ResolveAsset(project, specialMesh.Asset), project, out _); }
            catch { builder.AddBox(Vector3.Zero, 1, 1, 1); }
        }
        else if (specialMesh is not null && specialMeshType is "Sphere" or "Head") builder.AddSphere(Vector3.Zero, .5, 24, 16);
        else if (specialMesh is not null && specialMeshType == "Cylinder") builder.AddCylinder(new Vector3(0, -.5f, 0), new Vector3(0, .5f, 0), .5, 24, true, true);
        else if (specialMesh is not null && specialMeshType is "Wedge" or "ParallelRamp" or "RightAngleRamp") AddWedge(builder);
        else if (specialMesh is not null && specialMeshType == "CornerWedge") AddCornerWedge(builder);
        else if (specialMesh is not null && specialMeshType == "Prism") AddPrism(builder);
        else if (specialMesh is not null && specialMeshType == "Pyramid") AddPyramid(builder);
        else if (node.Type == "Part" && node.Shape == "Ball") builder.AddSphere(Vector3.Zero, .5, 24, 16);
        else if (node.Type == "Part" && node.Shape == "Cylinder") builder.AddCylinder(new Vector3(0, -.5f, 0), new Vector3(0, .5f, 0), .5, 24, true, true);
        else if (SceneNodeTypes.IsWedgeShape(node)) AddWedge(builder);
        else if (SceneNodeTypes.IsCornerWedgeShape(node)) AddCornerWedge(builder);
        else if (node.Type == "SpawnLocation") AddSpawnLocation(builder);
        else if (node.Type is "Seat" or "VehicleSeat") AddSeat(builder);
        else if (node.Type == "TrussPart") AddTruss(builder);
        else builder.AddBox(Vector3.Zero, 1, 1, 1);
        var decalParent = node.Type is "Decal" or "Texture" ? FindPartParent(project, node) : null;
        var geometry = builder.ToMeshGeometry3D();
        if (node.Type == "Texture" && decalParent is not null) ApplyTextureTiling(geometry, node, decalParent);
        var visual = new OutLineMeshGeometryModel3D { Geometry = geometry, Material = MakeMaterial(node), Transform = TransformForVisual(node, project), IsThrowingShadow = node.Type is not ("Decal" or "Texture" or "Attachment" or "Bone" or "Explosion") && node.CastShadow, IsHitTestVisible = node.Type is not ("Decal" or "Texture" or "Explosion"), IsTransparent = node.Type is ("ImageLabel" or "Decal" or "Texture" or "Explosion") || EffectiveTransparency(node) > 0, EnableOutline = false, OutlineColor = Colors.Orange, Visibility = node.Type is ("Decal" or "Texture" or "ImageLabel" or "Explosion") && !node.Visible ? System.Windows.Visibility.Collapsed : System.Windows.Visibility.Visible };
        if (specialMesh is not null) ApplySpecialMeshVertexColor(visual, specialMesh);
        if (node.Type == "MeshPart" && importedMaterialFactors is not null) gltfMaterialFactors[node.Id] = importedMaterialFactors;
        else gltfMaterialFactors.Remove(node.Id);
        if (importedMaterialFactors is { AlphaMode: "BLEND" or "MASK" }) visual.IsTransparent = true;
        if (node.Type == "MeshPart")
        {
            ApplyMeshPartMaterials(visual, node, project);
        }
        if (node.Type == "ImageLabel" && !string.IsNullOrWhiteSpace(node.Asset)) LoadImageAsset(visual, ResolveAsset(project, node.Asset), node);
        if (node.Type is "Decal" or "Texture" && !string.IsNullOrWhiteSpace(node.Asset)) LoadImageAsset(visual, ResolveAsset(project, node.Asset), node);
        if (node.Type == "Part" && !string.IsNullOrWhiteSpace(node.Texture)) LoadImageAsset(visual, ResolveTexture(project, node.Texture), node);
        if (specialMesh is not null && !string.IsNullOrWhiteSpace(specialMesh.Texture)) LoadImageAsset(visual, ResolveTexture(project, specialMesh.Texture), specialMesh);
        if (node.Type is "Decal" or "Texture" && visual.Material is not PhongMaterial { DiffuseMap: not null })
            visual.Visibility = System.Windows.Visibility.Collapsed;
        renderedAssetSources[node.Id] = GetAssetSource(node, project);
        return visual;
    }

    private static string GetAssetSource(SceneNode node, GameProject project) => node.Type switch
    {
        "ImageLabel" => ResolveAsset(project, node.Asset),
        "Decal" => $"{node.Face}|{ResolveAsset(project, node.Asset)}|{node.Transparency.ToString(System.Globalization.CultureInfo.InvariantCulture)}",
        "Texture" => $"{node.Face}|{ResolveAsset(project, node.Asset)}|{node.Transparency}|{node.StudsPerTileU}|{node.StudsPerTileV}|{node.OffsetStudsU}|{node.OffsetStudsV}|{string.Join(',', FindPartParent(project, node)?.Size ?? [])}",
        "MeshPart" => $"{ResolveAsset(project, node.Asset)}|{ResolveTexture(project, node.Texture)}|{MaterialKey(node)}|{string.Join('|', node.Children.Where(SceneNodeTypes.IsSurfaceAppearance).Select(surface => $"{ResolveAsset(project, surface.SurfaceAppearanceColorMap)}:{ResolveAsset(project, surface.SurfaceAppearanceNormalMap)}:{ResolveAsset(project, surface.SurfaceAppearanceRoughnessMap)}:{ResolveAsset(project, surface.SurfaceAppearanceMetalnessMap)}:{ResolveAsset(project, surface.SurfaceAppearanceEmissiveMask)}:{surface.SurfaceAppearanceColor}:{surface.SurfaceAppearanceEmissiveTint}:{surface.SurfaceAppearanceEmissiveStrength}"))}",
        "UnionOperation" => $"{ResolveAsset(project, node.Asset)}|{MaterialKey(node)}",
        "Part" => $"{node.Shape}|{ResolveTexture(project, node.Texture)}|{MaterialKey(node)}|{string.Join('|', node.Children.Where(SceneNodeTypes.IsSpecialMesh).Select(mesh => $"{(mesh.Type == "BlockMesh" ? "Brick" : mesh.Type == "CylinderMesh" ? "Cylinder" : mesh.Type == "FileMesh" ? "FileMesh" : mesh.SpecialMeshType)}:{mesh.SpecialMeshScale[0]},{mesh.SpecialMeshScale[1]},{mesh.SpecialMeshScale[2]}:{mesh.SpecialMeshOffset[0]},{mesh.SpecialMeshOffset[1]},{mesh.SpecialMeshOffset[2]}:{string.Join(',', mesh.SpecialMeshVertexColor)}:{ResolveAsset(project, mesh.Asset)}:{ResolveTexture(project, mesh.Texture)}"))}",
        "WedgePart" or "CornerWedgePart" or "SpawnLocation" or "TrussPart" or "Seat" or "VehicleSeat" => MaterialKey(node),
        _ => string.Empty
    };

    private static string MaterialKey(SceneNode node) => $"{node.Material}|{node.Transparency.ToString(System.Globalization.CultureInfo.InvariantCulture)}";

    private static void ApplySpecialMeshVertexColor(MeshGeometryModel3D visual, SceneNode specialMesh)
    {
        if (visual.Material is not PhongMaterial material) return;
        var tint = specialMesh.SpecialMeshVertexColor;
        var diffuse = material.DiffuseColor;
        material.DiffuseColor = new Color4(diffuse.Red * tint[0], diffuse.Green * tint[1], diffuse.Blue * tint[2], diffuse.Alpha);
    }

    private static float EffectiveTransparency(SceneNode node) => Math.Clamp(Math.Max(node.Transparency, node.Material == "Glass" ? .55f : 0), 0, 1);

    private bool IsRenderable(SceneNode node) => SceneNodeTypes.IsBasePart(node) || node.Type is "ImageLabel" or "Decal" or "Texture" or "Explosion" || showAttachmentGizmos && SceneNodeTypes.IsAttachment(node);

    private void UpdateAttachmentVisual(SceneNode attachment, GameProject project)
    {
        if (!visuals.TryGetValue(attachment.Id, out var visual)) return;
        visual.Transform = AttachmentTransformFor(attachment, project);
    }

    private static Transform3D AttachmentTransformFor(SceneNode attachment, GameProject project)
    {
        var parent = FindSceneParent(project, attachment);
        if (parent is null) return Transform3D.Identity;
        var transform = new Transform3DGroup();
        transform.Children.Add(new RotateTransform3D(new AxisAngleRotation3D(new Vector3D(0, 0, 1), attachment.Rotation[2])));
        transform.Children.Add(new RotateTransform3D(new AxisAngleRotation3D(new Vector3D(1, 0, 0), attachment.Rotation[0])));
        transform.Children.Add(new RotateTransform3D(new AxisAngleRotation3D(new Vector3D(0, 1, 0), attachment.Rotation[1])));
        transform.Children.Add(new TranslateTransform3D(attachment.Position[0], attachment.Position[1], attachment.Position[2]));
        transform.Children.Add(SceneNodeTypes.IsAttachment(parent)
            ? AttachmentTransformFor(parent, project)
            : TransformFor(parent, false));
        return transform;
    }

    private void RefreshBeams(GameProject project)
    {
        var workspaceNodes = GameProjectStore.Flatten(project.Workspace.Children);
        var parts = workspaceNodes.Where(SceneNodeTypes.IsBasePart).ToArray();
        var attachments = workspaceNodes.Where(SceneNodeTypes.IsAttachment)
            .ToDictionary(node => node.Id, StringComparer.Ordinal);
        var beams = workspaceNodes.Where(node => node.Type == "Beam" && node.Enabled).ToArray();
        hasBeamNodes = beams.Length > 0;
        var activeIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var beam in beams)
        {
            if (!attachments.TryGetValue(beam.Attachment0, out var first)
                || !attachments.TryGetValue(beam.Attachment1, out var second)
                || ReferenceEquals(first, second)) continue;
            if (!parts.Any(part => IsDescendantOf(first, part)) || !parts.Any(part => IsDescendantOf(second, part))) continue;
            var start = AttachmentTransformFor(first, project).Transform(new Point3D(0, 0, 0));
            var end = AttachmentTransformFor(second, project).Transform(new Point3D(0, 0, 0));
            if ((end - start).Length < .001 || beam.Width0 <= 0 && beam.Width1 <= 0) continue;
            activeIds.Add(beam.Id);
            var state = new BeamState(start, end, beam.Width0, beam.Width1, beam.Color, beam.Transparency);
            if (beamStates.TryGetValue(beam.Id, out var oldState) && oldState == state) continue;
            if (beamVisuals.Remove(beam.Id, out var previous)) viewport.Items.Remove(previous);
            var builder = new MeshBuilder();
            var startVector = ToVector(start);
            var endVector = ToVector(end);
            var axis = Vector3.Normalize(endVector - startVector);
            var radialX = Vector3.Normalize(Vector3.Cross(axis, Math.Abs(axis.Y) < .9f ? Vector3.UnitY : Vector3.UnitX));
            var radialY = Vector3.Cross(axis, radialX);
            const int sides = 12;
            for (var side = 0; side < sides; side++)
            {
                var angle0 = side * MathF.Tau / sides;
                var angle1 = (side + 1) * MathF.Tau / sides;
                var direction0 = radialX * MathF.Cos(angle0) + radialY * MathF.Sin(angle0);
                var direction1 = radialX * MathF.Cos(angle1) + radialY * MathF.Sin(angle1);
                builder.AddQuad(startVector + direction0 * beam.Width0 * .5f,
                    startVector + direction1 * beam.Width0 * .5f,
                    endVector + direction1 * beam.Width1 * .5f,
                    endVector + direction0 * beam.Width1 * .5f);
            }
            var visual = new OutLineMeshGeometryModel3D
            {
                Geometry = builder.ToMeshGeometry3D(), Material = MakeMaterial(beam),
                IsTransparent = beam.Transparency > 0, IsThrowingShadow = false,
                IsHitTestVisible = false, EnableOutline = beam.Id == selectedId,
                OutlineColor = Colors.Orange
            };
            beamVisuals[beam.Id] = visual;
            beamStates[beam.Id] = state;
            viewport.Items.Add(visual);
        }
        foreach (var id in beamVisuals.Keys.Where(id => !activeIds.Contains(id)).ToArray())
        {
            viewport.Items.Remove(beamVisuals[id]);
            beamVisuals.Remove(id);
            beamStates.Remove(id);
        }
    }

    private static SceneNode? FindSceneParent(GameProject project, SceneNode child) =>
        GameProjectStore.Flatten(project.Workspace.Children).FirstOrDefault(parent => parent.Children.Contains(child));

    private static SceneNode? FindPartParent(GameProject project, SceneNode child)
    {
        for (var parent = FindSceneParent(project, child); parent is not null; parent = FindSceneParent(project, parent))
            if (SceneNodeTypes.IsBasePart(parent)) return parent;
        return null;
    }

    private static SceneNode? FindAttachmentParent(GameProject project, SceneNode child)
    {
        for (var parent = FindSceneParent(project, child); parent is not null; parent = FindSceneParent(project, parent))
            if (SceneNodeTypes.IsAttachment(parent)) return parent;
        return null;
    }

    private static bool IsDescendantOf(SceneNode node, SceneNode ancestor)
        => ReferenceEquals(node, ancestor) || GameProjectStore.Flatten(ancestor.Children).Any(child => child.Id == node.Id);

    private void AdvanceTrails(GameProject project, float elapsedSeconds)
    {
        var nodes = GameProjectStore.Flatten(project.Workspace.Children);
        var attachments = nodes.Where(SceneNodeTypes.IsAttachment).ToDictionary(node => node.Id, StringComparer.Ordinal);
        foreach (var trail in nodes.Where(node => node.Type == "Trail"))
        {
            var now = trailTimes.GetValueOrDefault(trail.Id) + Math.Clamp(elapsedSeconds, 0, .25f);
            trailTimes[trail.Id] = now;
            if (!trailSamples.TryGetValue(trail.Id, out var samples)) trailSamples[trail.Id] = samples = [];
            if (trailClearVersions.GetValueOrDefault(trail.Id) != trail.TrailClearVersion)
            {
                samples.Clear();
                trailClearVersions[trail.Id] = trail.TrailClearVersion;
            }
            var references = (trail.Attachment0, trail.Attachment1);
            if (trailReferences.TryGetValue(trail.Id, out var oldReferences) && oldReferences != references) samples.Clear();
            trailReferences[trail.Id] = references;
            if (trailWasEnabled.TryGetValue(trail.Id, out var wasEnabled) && !wasEnabled && trail.Enabled) samples.Clear();
            trailWasEnabled[trail.Id] = trail.Enabled;
            if (!trail.Enabled || !attachments.TryGetValue(trail.Attachment0, out var first)
                || !attachments.TryGetValue(trail.Attachment1, out var second) || ReferenceEquals(first, second))
            {
                TrailGeometryService.AdvanceSamples(trail, samples, null, now);
                continue;
            }
            var firstPart = FindPartParent(project, first);
            var secondPart = FindPartParent(project, second);
            if (firstPart is null || secondPart is null)
            {
                TrailGeometryService.AdvanceSamples(trail, samples, null, now);
                continue;
            }
            var point0 = ToVector(AttachmentTransformFor(first, project).Transform(new Point3D(0, 0, 0)));
            var point1 = ToVector(AttachmentTransformFor(second, project).Transform(new Point3D(0, 0, 0)));
            TrailGeometryService.AdvanceSamples(trail, samples, new TrailSample(now, point0, point1), now);
        }
    }

    private void RefreshTrails(GameProject project)
    {
        var trails = GameProjectStore.Flatten(project.Workspace.Children).Where(node => node.Type == "Trail").ToArray();
        hasTrailNodes = trails.Length > 0;
        var activeIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var trail in trails)
        {
            if (!trailSamples.TryGetValue(trail.Id, out var samples) || samples.Count < 2) continue;
            var geometry = TrailGeometryService.Build(trail, samples, trailTimes.GetValueOrDefault(trail.Id),
                viewport.Camera is HelixToolkit.Wpf.SharpDX.PerspectiveCamera camera ? ToVector(camera.Position) : null);
            if (geometry.Positions is null || geometry.Positions.Count == 0) continue;
            activeIds.Add(trail.Id);
            if (!trailVisuals.TryGetValue(trail.Id, out var visual))
            {
                visual = new MeshGeometryModel3D { IsThrowingShadow = false, IsHitTestVisible = false, IsTransparent = true };
                trailVisuals[trail.Id] = visual;
                viewport.Items.Add(visual);
            }
            visual.Geometry = geometry;
            var material = ParticleEffectMaterial("#FFFFFF", 1, false);
            material.VertexColorBlendingFactor = 1;
            if (GetParticleTexture(project, trail.Texture) is { } texture) material.DiffuseMap = texture;
            visual.Material = material;
        }
        foreach (var id in trailVisuals.Keys.Where(id => !activeIds.Contains(id)).ToArray())
        {
            viewport.Items.Remove(trailVisuals[id]);
            trailVisuals.Remove(id);
        }
        var currentIds = trails.Select(trail => trail.Id).ToHashSet(StringComparer.Ordinal);
        foreach (var id in trailSamples.Keys.Where(id => !currentIds.Contains(id)).ToArray()) trailSamples.Remove(id);
        foreach (var id in trailTimes.Keys.Where(id => !currentIds.Contains(id)).ToArray()) trailTimes.Remove(id);
        foreach (var id in trailClearVersions.Keys.Where(id => !currentIds.Contains(id)).ToArray()) trailClearVersions.Remove(id);
        foreach (var id in trailWasEnabled.Keys.Where(id => !currentIds.Contains(id)).ToArray()) trailWasEnabled.Remove(id);
        foreach (var id in trailReferences.Keys.Where(id => !currentIds.Contains(id)).ToArray()) trailReferences.Remove(id);
    }

    public void UpdateParticleEffects(float elapsedSeconds)
    {
        if (activeProject is null) return;
        if (hasTrailNodes)
        {
            AdvanceTrails(activeProject, elapsedSeconds);
            RefreshTrails(activeProject);
        }
        if (!hasParticleEffects) return;
        var advanced = false;
        foreach (var effect in GameProjectStore.Flatten(activeProject.Workspace.Children).Where(SceneNodeTypes.IsParticleEffect))
            if ((effect.Enabled || effect.Type == "ParticleEmitter") && effect.TimeScale > 0)
            {
                particleEffectTimes[effect.Id] = particleEffectTimes.GetValueOrDefault(effect.Id) + Math.Clamp(elapsedSeconds, 0, .25f) * effect.TimeScale;
                advanced = true;
            }
        if (advanced) RefreshParticleEffects(activeProject);
    }

    private void RefreshParticleEffects(GameProject project)
    {
        var workspaceNodes = GameProjectStore.Flatten(project.Workspace.Children);
        var effects = workspaceNodes.Where(SceneNodeTypes.IsParticleEffect).ToArray();
        hasParticleEffects = effects.Length > 0;
        var activeIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var effect in effects)
        {
            if (effect.Type == "ParticleEmitter") UpdateParticleEmitterState(effect);
            else if (!effect.Enabled || effect.Type == "Smoke" && effect.Opacity <= 0) continue;
            var part = FindPartParent(project, effect);
            var attachment = FindAttachmentParent(project, effect);
            if (part is null) continue;
            if (effect.Type == "ParticleEmitter" && !HasVisibleParticleEmitterParticles(effect)) continue;
            activeIds.Add(effect.Id);
            var transform = ParticleEffectTransform(part, attachment, project);
            var phase = particleEffectTimes.GetValueOrDefault(effect.Id);
            var texture = effect.Type == "ParticleEmitter" ? GetParticleTexture(project, effect.Texture) : null;
            if (!particleEffectVisuals.TryGetValue(effect.Id, out var visual))
            {
                var outer = new MeshGeometryModel3D { IsThrowingShadow = false, IsHitTestVisible = false, IsTransparent = true };
                MeshGeometryModel3D? inner = effect.Type == "Fire"
                    ? new MeshGeometryModel3D { IsThrowingShadow = false, IsHitTestVisible = false, IsTransparent = true }
                    : null;
                visual = (outer, inner);
                particleEffectVisuals[effect.Id] = visual;
                viewport.Items.Add(outer);
                if (inner is not null) viewport.Items.Add(inner);
            }
            visual.Outer.Geometry = effect.Type == "ParticleEmitter"
                ? BuildParticleEmitterGeometry(effect, phase, attachment is null ? part.Size : [0, 0, 0], particleBursts.GetValueOrDefault(effect.Id), particleClearTimes.GetValueOrDefault(effect.Id, float.NegativeInfinity), particleDisabledTimes.GetValueOrDefault(effect.Id, float.PositiveInfinity), texture is not null ? CameraInParticleSpace(transform) : null)
                : BuildParticleEffectGeometry(effect, phase, false, attachment is null ? part.Size : [1, 1, 1]);
            var material = ParticleEffectMaterial(effect.Type == "ParticleEmitter" ? "#FFFFFF" : effect.Color,
                effect.Type == "ParticleEmitter" ? 1 : effect.Type == "Fire" ? .52f : effect.Type == "Sparkles" ? .9f : effect.Opacity * .38f,
                effect.Type is "Fire" or "Sparkles");
            if (effect.Type == "ParticleEmitter") material.VertexColorBlendingFactor = 1;
            if (texture is not null) material.DiffuseMap = texture;
            visual.Outer.Material = material;
            visual.Outer.Transform = transform;
            if (visual.Inner is not null)
            {
                visual.Inner.Geometry = BuildParticleEffectGeometry(effect, phase, true, attachment is null ? part.Size : [1, 1, 1]);
                visual.Inner.Material = ParticleEffectMaterial(effect.SecondaryColor, .72f, true);
                visual.Inner.Transform = transform;
            }
        }
        foreach (var id in particleEffectVisuals.Keys.Where(id => !activeIds.Contains(id)).ToArray())
        {
            var visual = particleEffectVisuals[id];
            viewport.Items.Remove(visual.Outer);
            if (visual.Inner is not null) viewport.Items.Remove(visual.Inner);
            particleEffectVisuals.Remove(id);
        }
        var workspaceIds = effects.Select(effect => effect.Id).ToHashSet(StringComparer.Ordinal);
        foreach (var id in particleEffectTimes.Keys.Where(id => !workspaceIds.Contains(id)).ToArray()) particleEffectTimes.Remove(id);
        foreach (var id in particleBursts.Keys.Where(id => !workspaceIds.Contains(id)).ToArray()) particleBursts.Remove(id);
        foreach (var id in particleClearVersions.Keys.Where(id => !workspaceIds.Contains(id)).ToArray()) particleClearVersions.Remove(id);
        foreach (var id in particleClearTimes.Keys.Where(id => !workspaceIds.Contains(id)).ToArray()) particleClearTimes.Remove(id);
        foreach (var id in particleDisabledTimes.Keys.Where(id => !workspaceIds.Contains(id)).ToArray()) particleDisabledTimes.Remove(id);
        foreach (var id in particleWasEnabled.Keys.Where(id => !workspaceIds.Contains(id)).ToArray()) particleWasEnabled.Remove(id);
    }

    private static Transform3D ParticleEffectTransform(SceneNode part, SceneNode? attachment, GameProject project)
    {
        if (attachment is null) return TransformFor(part, false);
        return AttachmentTransformFor(attachment, project);
    }

    private (Vector3 Position, Vector3 Up)? CameraInParticleSpace(Transform3D transform)
    {
        if (viewport.Camera is not HelixToolkit.Wpf.SharpDX.PerspectiveCamera camera || transform.Inverse is not { } inverse) return null;
        var position = inverse.Transform(camera.Position);
        var upPoint = inverse.Transform(camera.Position + camera.UpDirection);
        return (ToVector(position), Vector3.Normalize(ToVector(upPoint) - ToVector(position)));
    }

    private TextureModel? GetParticleTexture(GameProject project, string relative)
    {
        if (string.IsNullOrWhiteSpace(relative)) return null;
        var path = ResolveTexture(project, relative);
        if (path.Length == 0 || !File.Exists(path)) return null;
        try
        {
            var modified = File.GetLastWriteTimeUtc(path);
            if (particleTextures.TryGetValue(path, out var cached) && cached.Modified == modified) return cached.Texture;
            ValidateImageFile(path);
            var texture = TextureModel.Create(path);
            particleTextures[path] = (modified, texture);
            return texture;
        }
        catch
        {
            return null;
        }
    }

    private void UpdateParticleEmitterState(SceneNode effect)
    {
        var phase = particleEffectTimes.GetValueOrDefault(effect.Id);
        if (particleClearVersions.GetValueOrDefault(effect.Id) != effect.ParticleClearVersion)
        {
            particleBursts.Remove(effect.Id);
            particleClearTimes[effect.Id] = phase;
        }
        particleClearVersions[effect.Id] = effect.ParticleClearVersion;
        if (!particleWasEnabled.TryGetValue(effect.Id, out var wasEnabled))
        {
            if (!effect.Enabled) particleDisabledTimes[effect.Id] = phase - effect.LifetimeRange[1];
        }
        else if (wasEnabled != effect.Enabled)
        {
            if (effect.Enabled) particleDisabledTimes.Remove(effect.Id);
            else particleDisabledTimes[effect.Id] = phase;
        }
        particleWasEnabled[effect.Id] = effect.Enabled;
        if (effect.PendingParticleEmits > 0)
        {
            if (!particleBursts.TryGetValue(effect.Id, out var bursts)) particleBursts[effect.Id] = bursts = [];
            bursts.Add(new ParticleBurst(phase, effect.PendingParticleEmits));
            effect.PendingParticleEmits = 0;
        }
        if (particleBursts.TryGetValue(effect.Id, out var active))
            active.RemoveAll(burst => phase - burst.StartedAt >= effect.LifetimeRange[1]);
    }

    private bool HasVisibleParticleEmitterParticles(SceneNode effect)
    {
        if (effect.TransparencySequence.Count > 0
            ? effect.TransparencySequence.All(point => point.Value - point.Envelope >= 1)
            : effect.Transparency >= 1) return false;
        if (effect.SizeSequence.Count > 0
            ? effect.SizeSequence.All(point => point.Value + point.Envelope <= 0)
            : effect.EffectSize <= 0) return false;
        if (particleBursts.TryGetValue(effect.Id, out var bursts) && bursts.Count > 0) return true;
        if (effect.Rate <= 0) return false;
        if (effect.Enabled) return true;
        return particleDisabledTimes.TryGetValue(effect.Id, out var stoppedAt)
            && particleEffectTimes.GetValueOrDefault(effect.Id) - stoppedAt < effect.LifetimeRange[1];
    }

    private static HelixToolkit.SharpDX.Core.MeshGeometry3D BuildParticleEmitterGeometry(
        SceneNode effect, float phase, float[] parentSize, List<ParticleBurst>? bursts, float clearedAt, float disabledAt,
        (Vector3 Position, Vector3 Up)? camera)
    {
        var builder = new MeshBuilder();
        var colors = new Color4Collection();
        var emitted = 0;
        if (effect.Rate > 0)
        {
            var count = Math.Min(200, (int)MathF.Ceiling(effect.Rate * effect.LifetimeRange[1]));
            for (var index = 0; index < count; index++)
            {
                var lifetime = ParticleRange(effect.LifetimeRange, ParticleHash(index, 19));
                var age = (phase + (index + .5f) / effect.Rate) % lifetime;
                var bornAt = phase - age;
                if (bornAt < clearedAt || bornAt > disabledAt) continue;
                AddEmitterParticle(builder, colors, effect, parentSize, index, age, lifetime, camera);
                emitted++;
            }
        }
        if (bursts is not null)
            foreach (var burst in bursts)
            {
                var age = phase - burst.StartedAt;
                for (var index = 0; index < burst.Count && emitted < 300; index++)
                {
                    var lifetime = ParticleRange(effect.LifetimeRange, ParticleHash(index + burst.Count, 29));
                    if (age >= lifetime) continue;
                    AddEmitterParticle(builder, colors, effect, parentSize, index + 1000, age, lifetime, camera);
                    emitted++;
                }
            }
        var geometry = builder.ToMeshGeometry3D();
        geometry.Colors = colors;
        return geometry;
    }

    private static void AddEmitterParticle(MeshBuilder builder, Color4Collection colors, SceneNode effect, float[] parentSize, int index, float age, float lifetime,
        (Vector3 Position, Vector3 Up)? camera)
    {
        var spreadX = (ParticleHash(index, 31) - .5f) * effect.SpreadAngle[0] * MathF.PI / 180;
        var spreadY = (ParticleHash(index, 37) - .5f) * effect.SpreadAngle[1] * MathF.PI / 180;
        var local = Vector3.Normalize(new Vector3(MathF.Sin(spreadX), MathF.Cos(spreadX) * MathF.Cos(spreadY), MathF.Sin(spreadY)));
        var direction = effect.EmissionDirection switch
        {
            "Bottom" => -local,
            "Right" => new Vector3(local.Y, local.X, local.Z),
            "Left" => new Vector3(-local.Y, local.X, local.Z),
            "Front" => new Vector3(local.X, local.Z, -local.Y),
            "Back" => new Vector3(local.X, local.Z, local.Y),
            _ => local
        };
        var origin = new Vector3((ParticleHash(index, 41) - .5f) * parentSize[0],
            (ParticleHash(index, 43) - .5f) * parentSize[1],
            (ParticleHash(index, 47) - .5f) * parentSize[2]);
        var speed = ParticleRange(effect.SpeedRange, ParticleHash(index, 53));
        var position = origin + direction * speed * age;
        var progress = age / lifetime;
        var size = ParticleSequenceService.SampleNumber(effect.SizeSequence, effect.EffectSize, progress, ParticleHash(index, 59));
        var transparency = ParticleSequenceService.SampleNumber(effect.TransparencySequence, effect.Transparency, progress, ParticleHash(index, 61));
        if (size <= 0 || transparency >= 1) return;
        var color = ParticleSequenceService.SampleColor(effect.ColorSequence, effect.Color, progress);
        var tint = new Color4(color.R / 255f, color.G / 255f, color.B / 255f, 1 - Math.Clamp(transparency, 0, 1));
        var radius = MathF.Max(.025f, size * .35f);
        var first = builder.Positions.Count;
        if (camera is not { } view)
        {
            builder.AddSphere(position, radius, 8, 6);
        }
        else
        {
            var towardCamera = view.Position - position;
            if (towardCamera.LengthSquared() < .000001f) towardCamera = Vector3.UnitZ;
            towardCamera = Vector3.Normalize(towardCamera);
            var right = Vector3.Cross(view.Up, towardCamera);
            if (right.LengthSquared() < .000001f) right = Vector3.Cross(Vector3.UnitX, towardCamera);
            right = Vector3.Normalize(right) * radius;
            var up = Vector3.Normalize(Vector3.Cross(towardCamera, right)) * radius;
            builder.AddQuad(position - right - up, position + right - up, position + right + up, position - right + up);
        }
        for (var vertex = first; vertex < builder.Positions.Count; vertex++) colors.Add(tint);
    }

    private static float ParticleRange(float[] range, float fraction) => range[0] + (range[1] - range[0]) * fraction;

    private static float ParticleHash(int index, int seed)
    {
        var value = MathF.Sin(index * 12.9898f + seed * 78.233f) * 43758.5453f;
        return value - MathF.Floor(value);
    }

    private static HelixToolkit.SharpDX.Core.MeshGeometry3D BuildParticleEffectGeometry(SceneNode effect, float time, bool inner, float[] parentSize)
    {
        var builder = new MeshBuilder();
        if (effect.Type == "Sparkles")
        {
            for (var index = 0; index < 20; index++)
            {
                var age = (time * .7f + (float)index / 20) % 1;
                var twinkle = .25f + .75f * MathF.Abs(MathF.Sin(age * MathF.PI));
                var x = MathF.Sin(index * 12.9898f) * parentSize[0] * .48f;
                var y = MathF.Sin(index * 78.233f) * parentSize[1] * .48f + age * .25f;
                var z = MathF.Sin(index * 43.758f) * parentSize[2] * .48f;
                builder.AddSphere(new Vector3(x, y, z), .025f + .08f * twinkle, 8, 6);
            }
            return builder.ToMeshGeometry3D();
        }
        var count = effect.Type == "Fire" ? inner ? 7 : 10 : 8;
        var size = effect.EffectSize;
        var rise = effect.Type == "Fire" ? effect.Heat : effect.RiseVelocity;
        for (var index = 0; index < count; index++)
        {
            var age = (time * (effect.Type == "Fire" ? 1.3f : .55f) + (float)index / count) % 1;
            var angle = index * 2.39996f + time * .35f;
            var spread = size * (inner ? .07f : effect.Type == "Fire" ? .16f : .3f) * (effect.Type == "Fire" ? 1 - age * .55f : 1 + age * .5f);
            var height = MathF.Sign(rise) * age * MathF.Min(MathF.Abs(rise) * .22f + size * .3f, size * 2.5f);
            var radius = size * (effect.Type == "Fire" ? inner ? .095f : .15f : .14f + age * .09f);
            radius *= effect.Type == "Fire" ? 1 - age * .55f : 1;
            builder.AddSphere(new Vector3(MathF.Cos(angle) * spread, height, MathF.Sin(angle) * spread), Math.Max(.02f, radius), 8, 6);
        }
        return builder.ToMeshGeometry3D();
    }

    private static PhongMaterial ParticleEffectMaterial(string color, float opacity, bool emissive)
    {
        System.Windows.Media.Color parsed;
        try { parsed = (System.Windows.Media.Color)ColorConverter.ConvertFromString(color); }
        catch { parsed = Colors.White; }
        var red = parsed.R / 255f;
        var green = parsed.G / 255f;
        var blue = parsed.B / 255f;
        return new PhongMaterial
        {
            DiffuseColor = new Color4(red, green, blue, Math.Clamp(opacity, 0, 1)),
            EmissiveColor = emissive ? new Color4(red * .45f, green * .45f, blue * .45f, 1) : new Color4(0, 0, 0, 1),
            SpecularColor = new Color4(0, 0, 0, 1)
        };
    }

    private static void ApplyTextureTiling(HelixToolkit.SharpDX.Core.MeshGeometry3D geometry, SceneNode texture, SceneNode parent)
    {
        if (geometry.TextureCoordinates is null) return;
        var width = texture.Face is "Left" or "Right" ? Math.Abs(parent.Size[2]) : Math.Abs(parent.Size[0]);
        var height = texture.Face is "Top" or "Bottom" ? Math.Abs(parent.Size[2]) : Math.Abs(parent.Size[1]);
        var uScale = width / texture.StudsPerTileU;
        var vScale = height / texture.StudsPerTileV;
        var uOffset = texture.OffsetStudsU / texture.StudsPerTileU;
        var vOffset = texture.OffsetStudsV / texture.StudsPerTileV;
        for (var index = 0; index < geometry.TextureCoordinates.Count; index++)
        {
            var uv = geometry.TextureCoordinates[index];
            geometry.TextureCoordinates[index] = new Vector2(uv.X * uScale + uOffset, uv.Y * vScale + vOffset);
        }
    }

    private static void AddDecalFace(MeshBuilder builder, string face)
    {
        const float edge = .5f;
        const float surface = .502f;
        switch (face)
        {
            case "Back":
                builder.AddQuad(new Vector3(-edge, -edge, surface), new Vector3(edge, -edge, surface), new Vector3(edge, edge, surface), new Vector3(-edge, edge, surface));
                break;
            case "Left":
                builder.AddQuad(new Vector3(-surface, -edge, -edge), new Vector3(-surface, -edge, edge), new Vector3(-surface, edge, edge), new Vector3(-surface, edge, -edge));
                break;
            case "Right":
                builder.AddQuad(new Vector3(surface, -edge, edge), new Vector3(surface, -edge, -edge), new Vector3(surface, edge, -edge), new Vector3(surface, edge, edge));
                break;
            case "Top":
                builder.AddQuad(new Vector3(-edge, surface, edge), new Vector3(edge, surface, edge), new Vector3(edge, surface, -edge), new Vector3(-edge, surface, -edge));
                break;
            case "Bottom":
                builder.AddQuad(new Vector3(-edge, -surface, -edge), new Vector3(edge, -surface, -edge), new Vector3(edge, -surface, edge), new Vector3(-edge, -surface, edge));
                break;
            default:
                builder.AddQuad(new Vector3(edge, -edge, -surface), new Vector3(-edge, -edge, -surface), new Vector3(-edge, edge, -surface), new Vector3(edge, edge, -surface));
                break;
        }
    }

    private static Point3D FaceCenter(string face) => face switch
    {
        "Back" => new Point3D(0, 0, .501),
        "Left" => new Point3D(-.501, 0, 0),
        "Right" => new Point3D(.501, 0, 0),
        "Top" => new Point3D(0, .501, 0),
        "Bottom" => new Point3D(0, -.501, 0),
        _ => new Point3D(0, 0, -.501)
    };

    private static Vector3D FaceNormal(string face) => face switch
    {
        "Back" => new Vector3D(0, 0, 1),
        "Left" => new Vector3D(-1, 0, 0),
        "Right" => new Vector3D(1, 0, 0),
        "Top" => new Vector3D(0, 1, 0),
        "Bottom" => new Vector3D(0, -1, 0),
        _ => new Vector3D(0, 0, -1)
    };

    private static void AddWedge(MeshBuilder builder)
    {
        var a = new Vector3(-.5f, -.5f, -.5f);
        var b = new Vector3(.5f, -.5f, -.5f);
        var c = new Vector3(.5f, -.5f, .5f);
        var d = new Vector3(-.5f, -.5f, .5f);
        var e = new Vector3(-.5f, .5f, .5f);
        var f = new Vector3(.5f, .5f, .5f);
        builder.AddQuad(a, b, c, d);
        builder.AddQuad(d, c, f, e);
        builder.AddQuad(a, e, f, b);
        builder.AddTriangle(a, d, e);
        builder.AddTriangle(b, f, c);
    }

    private static void AddCornerWedge(MeshBuilder builder)
    {
        var a = new Vector3(-.5f, -.5f, -.5f);
        var b = new Vector3(.5f, -.5f, -.5f);
        var c = new Vector3(.5f, -.5f, .5f);
        var d = new Vector3(-.5f, -.5f, .5f);
        var e = new Vector3(-.5f, .5f, .5f);
        builder.AddQuad(a, b, c, d);
        builder.AddTriangle(a, d, e);
        builder.AddTriangle(d, c, e);
        builder.AddTriangle(c, b, e);
        builder.AddTriangle(b, a, e);
    }

    private static void AddPrism(MeshBuilder builder)
    {
        var a = new Vector3(-.5f, -.5f, -.5f);
        var b = new Vector3(.5f, -.5f, -.5f);
        var c = new Vector3(0, .5f, -.5f);
        var d = new Vector3(-.5f, -.5f, .5f);
        var e = new Vector3(.5f, -.5f, .5f);
        var f = new Vector3(0, .5f, .5f);
        builder.AddTriangle(a, b, c);
        builder.AddTriangle(d, f, e);
        builder.AddQuad(a, d, e, b);
        builder.AddQuad(a, c, f, d);
        builder.AddQuad(b, e, f, c);
    }

    private static void AddPyramid(MeshBuilder builder)
    {
        var a = new Vector3(-.5f, -.5f, -.5f);
        var b = new Vector3(.5f, -.5f, -.5f);
        var c = new Vector3(.5f, -.5f, .5f);
        var d = new Vector3(-.5f, -.5f, .5f);
        var tip = new Vector3(0, .5f, 0);
        builder.AddQuad(a, b, c, d);
        builder.AddTriangle(a, tip, b);
        builder.AddTriangle(b, tip, c);
        builder.AddTriangle(c, tip, d);
        builder.AddTriangle(d, tip, a);
    }

    private static void AddSpawnLocation(MeshBuilder builder)
    {
        builder.AddBox(new Vector3(0, -.06f, 0), 1, .88, 1);
        builder.AddBox(new Vector3(0, .41f, 0), .65, .06, .13);
        builder.AddBox(new Vector3(0, .41f, 0), .13, .06, .65);
    }

    private static void AddSeat(MeshBuilder builder)
    {
        builder.AddBox(new Vector3(0, .25f, 0), 1, .5, 1);
        builder.AddBox(new Vector3(0, .08f, .42f), 1, .84, .16);
    }

    private static void AddTruss(MeshBuilder builder)
    {
        foreach (var x in new[] { -.42f, .42f })
        foreach (var z in new[] { -.42f, .42f })
            builder.AddBox(new Vector3(x, 0, z), .12, 1, .12);
        foreach (var y in new[] { -.42f, 0, .42f })
        {
            builder.AddBox(new Vector3(0, y, -.42f), .9, .1, .1);
            builder.AddBox(new Vector3(0, y, .42f), .9, .1, .1);
            builder.AddBox(new Vector3(-.42f, y, 0), .1, .1, .9);
            builder.AddBox(new Vector3(.42f, y, 0), .1, .1, .9);
        }
        builder.AddCylinder(new Vector3(-.42f, -.42f, -.42f), new Vector3(.42f, .42f, -.42f), .045, 8, true, true);
        builder.AddCylinder(new Vector3(.42f, -.42f, .42f), new Vector3(-.42f, .42f, .42f), .045, 8, true, true);
    }

    private void RefreshObjectLights(GameProject project)
    {
        foreach (var light in objectLights) viewport.Items.Remove(light);
        objectLights.Clear();
        foreach (var parent in GameProjectStore.Flatten(project.Workspace.Children).Where(SceneNodeTypes.IsBasePart))
        {
            foreach (var node in parent.Children.Where(SceneNodeTypes.IsLight))
            {
                if (!node.Enabled) continue;
                System.Windows.Media.Color color;
                try { color = (System.Windows.Media.Color)ColorConverter.ConvertFromString(node.Color); }
                catch { color = Colors.White; }
                var strength = Math.Clamp(node.Brightness, 0, 8);
                color = System.Windows.Media.Color.FromRgb(
                    (byte)Math.Clamp(color.R * strength, 0, 255),
                    (byte)Math.Clamp(color.G * strength, 0, 255),
                    (byte)Math.Clamp(color.B * strength, 0, 255));
                var rotation = TransformFor(parent, includeScale: false);
                var offset = new Vector3D(node.Position[0], node.Position[1], node.Position[2]);
                Light3D light;
                if (node.Type == "SurfaceLight")
                {
                    var position = TransformFor(parent).Transform(FaceCenter(node.Face)) + rotation.Transform(offset);
                    var direction = rotation.Transform(FaceNormal(node.Face));
                    direction.Normalize();
                    light = new SpotLight3D
                    {
                        Color = color, Position = position, Range = Math.Clamp(node.Range, 1, 1000),
                        Direction = direction,
                        InnerAngle = Math.Clamp(node.Angle * .65f, 1, 170), OuterAngle = Math.Clamp(node.Angle, 1, 175)
                    };
                }
                else
                {
                    var position = rotation.Transform(new Point3D(node.Position[0], node.Position[1], node.Position[2]));
                    var direction = LookDirection(parent.Rotation[0] + node.Rotation[0], parent.Rotation[1] + node.Rotation[1]);
                    light = node.Type == "SpotLight"
                        ? new SpotLight3D
                        {
                            Color = color, Position = position, Range = Math.Clamp(node.Range, 1, 1000),
                            Direction = new Vector3D(direction.X, direction.Y, direction.Z),
                            InnerAngle = Math.Clamp(node.Angle * .65f, 1, 170), OuterAngle = Math.Clamp(node.Angle, 1, 175)
                        }
                        : new PointLight3D { Color = color, Position = position, Range = Math.Clamp(node.Range, 1, 1000) };
                }
                objectLights.Add(light);
                viewport.Items.Add(light);
            }
        }
    }

    private void RefreshHighlights(GameProject project)
    {
        foreach (var fill in highlightFills.Values) viewport.Items.Remove(fill);
        highlightFills.Clear();
        highlightSources.Clear();
        var explicitTargets = GameProjectStore.Flatten(project.Workspace.Children)
            .Where(node => node.Type == "Highlight" && node.Enabled && node.Adornee.Length > 0)
            .GroupBy(node => node.Adornee, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.First(), StringComparer.Ordinal);

        void Visit(SceneNode node, SceneNode? inheritedHighlight)
        {
            explicitTargets.TryGetValue(node.Id, out var explicitHighlight);
            var highlight = explicitHighlight
                ?? node.Children.FirstOrDefault(child => child.Type == "Highlight" && child.Enabled && child.Adornee.Length == 0)
                ?? inheritedHighlight;
            if (SceneNodeTypes.IsBasePart(node) && highlight is not null && visuals.TryGetValue(node.Id, out var target))
            {
                highlightSources[node.Id] = highlight;
                var color = ParseHighlightColor(highlight.FillColor, highlight.FillTransparency, Colors.DeepSkyBlue);
                var fill = new MeshGeometryModel3D
                {
                    Geometry = target.Geometry,
                    Material = new PhongMaterial { DiffuseColor = new Color4(color.R / 255f, color.G / 255f, color.B / 255f, color.A / 255f) },
                    Transform = HighlightTransformFor(node),
                    IsTransparent = true,
                    IsHitTestVisible = false,
                    IsThrowingShadow = false,
                    Visibility = color.A == 0 ? System.Windows.Visibility.Collapsed : System.Windows.Visibility.Visible
                };
                highlightFills[node.Id] = fill;
                viewport.Items.Add(fill);
            }
            foreach (var child in node.Children.Where(child => child.Type != "Highlight")) Visit(child, highlight);
        }

        Visit(project.Workspace, null);
    }

    private void RefreshSelectionAdornments(GameProject project)
    {
        foreach (var (surface, outline) in selectionBoxVisuals.Values)
        {
            if (surface is not null) viewport.Items.Remove(surface);
            if (outline is not null) viewport.Items.Remove(outline);
        }
        selectionBoxVisuals.Clear();
        foreach (var (surface, outline) in selectionSphereVisuals.Values)
        {
            if (surface is not null) viewport.Items.Remove(surface);
            if (outline is not null) viewport.Items.Remove(outline);
        }
        selectionSphereVisuals.Clear();
        foreach (var visual in handleAdornmentVisuals.Values) viewport.Items.Remove(visual);
        handleAdornmentVisuals.Clear();
        var workspaceNodes = GameProjectStore.Flatten(project.Workspace.Children);
        var targets = workspaceNodes.ToDictionary(node => node.Id, StringComparer.Ordinal);
        hasSelectionAdornments = workspaceNodes.Any(node => node.Type is "SelectionBox" or "SelectionSphere" || LocalHandleAdornmentData.IsLocalAdornment(node));
        foreach (var handle in workspaceNodes.Where(LocalHandleAdornmentData.IsLocalAdornment))
        {
            targets.TryGetValue(handle.Adornee, out var target);
            if (handle.Type == "WireframeHandleAdornment")
            {
                var groups = LocalWireframeAdornmentGeometry.Create(handle,target)
                    .GroupBy(line => (line.R,line.G,line.B,line.Opacity,line.Thickness));
                int groupIndex = 0;
                foreach (var group in groups)
                {
                    var lines = new LineBuilder();
                    foreach (var segment in group)
                        lines.AddLine(new Vector3(segment.From.X,segment.From.Y,segment.From.Z),new Vector3(segment.To.X,segment.To.Y,segment.To.Z));
                    var visual = new LineGeometryModel3D
                    {
                        Geometry = lines.ToLineGeometry3D(true),
                        Color = System.Windows.Media.Color.FromScRgb(group.Key.Opacity,group.Key.R,group.Key.G,group.Key.B),
                        Thickness = group.Key.Thickness,
                        IsHitTestVisible = false
                    };
                    handleAdornmentVisuals[$"{handle.Id}:{groupIndex++}"] = visual;
                    viewport.Items.Add(visual);
                }
                continue;
            }
            if(LocalHandleAdornmentData.IsPartHandles(handle))
            {
                if(target is null||!LocalPartHandlesGeometry.TryCreate(handle,target,out var handles))continue;
                Vector3 ConvertVector(System.Numerics.Vector3 v)=>new(v.X,v.Y,v.Z);
                if(handles.Markers.Length>0)
                {
                    var markers=new MeshBuilder();
                    foreach(var marker in handles.Markers)
                    {
                        if(marker.Arrow)markers.AddArrow(ConvertVector(marker.Center),ConvertVector(marker.Tip),marker.Radius,2,16);
                        else markers.AddSphere(ConvertVector(marker.Center),marker.Radius,16,12);
                    }
                    var markerVisual=new MeshGeometryModel3D
                    {
                        Geometry=markers.ToMeshGeometry3D(),
                        Material=new PhongMaterial { DiffuseColor=new Color4(handles.Color[0],handles.Color[1],handles.Color[2],handles.Opacity) },
                        IsTransparent=handles.Opacity<1,IsHitTestVisible=false,IsThrowingShadow=false
                    };
                    handleAdornmentVisuals[handle.Id]=markerVisual;viewport.Items.Add(markerVisual);
                }
                if(handles.Arcs.Length>0)
                {
                    var rings=new LineBuilder();
                    foreach(var arc in handles.Arcs)rings.AddLine(ConvertVector(arc.From),ConvertVector(arc.To));
                    var ringVisual=new LineGeometryModel3D
                    {
                        Geometry=rings.ToLineGeometry3D(true),
                        Color=System.Windows.Media.Color.FromScRgb(handles.Opacity,handles.Color[0],handles.Color[1],handles.Color[2]),
                        Thickness=2,IsHitTestVisible=false
                    };
                    handleAdornmentVisuals[handle.Id+":arcs"]=ringVisual;viewport.Items.Add(ringVisual);
                }
                continue;
            }
            if (target is null || !LocalHandleAdornmentGeometry.TryCreate(handle, target, out var preview)) continue;
            var frame = preview.WorldFrame;
            var transform = new MatrixTransform3D(new Matrix3D(
                frame[3], frame[6], frame[9], 0,
                frame[4], frame[7], frame[10], 0,
                frame[5], frame[8], frame[11], 0,
                frame[0], frame[1], frame[2], 1));
            if (preview.LineEnd is { } end)
            {
                var lineBuilder = new LineBuilder();
                lineBuilder.AddLine(Vector3.Zero, new Vector3(end.X,end.Y,end.Z));
                var line = new LineGeometryModel3D
                {
                    Geometry = lineBuilder.ToLineGeometry3D(true),
                    Color = System.Windows.Media.Color.FromScRgb(preview.Opacity, preview.Color[0], preview.Color[1], preview.Color[2]),
                    Thickness = preview.LineThickness,
                    Transform = transform,
                    IsHitTestVisible = false
                };
                handleAdornmentVisuals[handle.Id] = line;
                viewport.Items.Add(line);
                continue;
            }
            if(preview.ImageSize is {} imageSize && preview.ImageAsset is {} imageAsset)
            {
                if(GetParticleTexture(project,imageAsset) is not {} texture)continue;
                var quad=new MeshBuilder();
                float x=imageSize[0]/2,y=imageSize[1]/2;
                quad.AddQuad(new Vector3(-x,-y,0),new Vector3(-x,y,0),new Vector3(x,y,0),new Vector3(x,-y,0));
                var visual=new MeshGeometryModel3D
                {
                    Geometry=quad.ToMeshGeometry3D(),
                    Material=new PhongMaterial { DiffuseMap=texture,DiffuseColor=new Color4(preview.Color[0],preview.Color[1],preview.Color[2],preview.Opacity) },
                    Transform=transform,IsTransparent=true,IsHitTestVisible=false,IsThrowingShadow=false,
                    CullMode=preview.ImageDoubleSided?SharpDX.Direct3D11.CullMode.None:SharpDX.Direct3D11.CullMode.Back
                };
                handleAdornmentVisuals[handle.Id]=visual;viewport.Items.Add(visual);continue;
            }
            var builder = new MeshBuilder();
            if (preview.RadialTriangles is { } triangles)
            {
                for (int i = 0; i < triangles.Length; i += 3)
                    builder.AddTriangle(new Vector3(triangles[i].X, triangles[i].Y, triangles[i].Z),
                        new Vector3(triangles[i + 1].X, triangles[i + 1].Y, triangles[i + 1].Z),
                        new Vector3(triangles[i + 2].X, triangles[i + 2].Y, triangles[i + 2].Z));
            }
            else if (preview.Sphere) builder.AddSphere(Vector3.Zero, preview.Radius, 32, 24);
            else builder.AddBox(Vector3.Zero, preview.Size[0], preview.Size[1], preview.Size[2]);
            var mesh = new MeshGeometryModel3D
            {
                Geometry = builder.ToMeshGeometry3D(),
                Material = new PhongMaterial { DiffuseColor = new Color4(preview.Color[0], preview.Color[1], preview.Color[2], preview.Opacity) },
                Transform = transform,
                IsTransparent = preview.Opacity < 1,
                IsHitTestVisible = false,
                IsThrowingShadow = false
            };
            handleAdornmentVisuals[handle.Id] = mesh;
            viewport.Items.Add(mesh);
        }
        foreach (var box in workspaceNodes.Where(node => node.Type is ("SelectionBox" or "SelectionSphere") && node.Visible))
        {
            if (!targets.TryGetValue(box.Adornee, out var target) || !TryGetSelectionBounds(target, out var size, out var transform)) continue;
            var isSphere = box.Type == "SelectionSphere";
            var sphereRadius = size.Length() / 2;
            MeshGeometryModel3D? surface = null;
            MeshGeometryModel3D? outline = null;
            if (box.SurfaceTransparency < 1)
            {
                var builder = new MeshBuilder();
                if (isSphere) builder.AddSphere(Vector3.Zero, sphereRadius + .002f, 32, 24);
                else builder.AddBox(Vector3.Zero, size.X + .004f, size.Y + .004f, size.Z + .004f);
                var color = ParseHighlightColor(box.SurfaceColor3, box.SurfaceTransparency, Colors.White);
                surface = new MeshGeometryModel3D
                {
                    Geometry = builder.ToMeshGeometry3D(),
                    Material = new PhongMaterial { DiffuseColor = new Color4(color.R / 255f, color.G / 255f, color.B / 255f, color.A / 255f) },
                    Transform = transform, IsTransparent = true, IsHitTestVisible = false, IsThrowingShadow = false
                };
                viewport.Items.Add(surface);
            }
            if ((isSphere || box.LineThickness > 0) && box.Transparency < 1)
            {
                var builder = new MeshBuilder();
                if (isSphere) AddSelectionSphereRings(builder, sphereRadius);
                else
                {
                    var thickness = Math.Clamp(box.LineThickness, .001f, 10);
                    foreach (var y in new[] { -size.Y / 2, size.Y / 2 })
                    foreach (var z in new[] { -size.Z / 2, size.Z / 2 })
                        builder.AddBox(new Vector3(0, y, z), size.X + thickness, thickness, thickness);
                    foreach (var x in new[] { -size.X / 2, size.X / 2 })
                    foreach (var z in new[] { -size.Z / 2, size.Z / 2 })
                        builder.AddBox(new Vector3(x, 0, z), thickness, size.Y + thickness, thickness);
                    foreach (var x in new[] { -size.X / 2, size.X / 2 })
                    foreach (var y in new[] { -size.Y / 2, size.Y / 2 })
                        builder.AddBox(new Vector3(x, y, 0), thickness, thickness, size.Z + thickness);
                }
                var color = ParseHighlightColor(box.Color, box.Transparency, Colors.White);
                outline = new MeshGeometryModel3D
                {
                    Geometry = builder.ToMeshGeometry3D(),
                    Material = new PhongMaterial { DiffuseColor = new Color4(color.R / 255f, color.G / 255f, color.B / 255f, color.A / 255f) },
                    Transform = transform, IsTransparent = box.Transparency > 0, IsHitTestVisible = false, IsThrowingShadow = false
                };
                viewport.Items.Add(outline);
            }
            if (isSphere) selectionSphereVisuals[box.Id] = (surface, outline);
            else selectionBoxVisuals[box.Id] = (surface, outline);
        }
    }

    private static void AddSelectionSphereRings(MeshBuilder builder, float radius)
    {
        var thickness = Math.Clamp(radius * .015f, .015f, .12f);
        const int segments = 32;
        for (var axis = 0; axis < 3; axis++)
        for (var segment = 0; segment < segments; segment++)
        {
            Vector3 Point(float angle)
            {
                var cosine = MathF.Cos(angle) * radius;
                var sine = MathF.Sin(angle) * radius;
                return axis switch
                {
                    0 => new Vector3(0, cosine, sine),
                    1 => new Vector3(cosine, 0, sine),
                    _ => new Vector3(cosine, sine, 0)
                };
            }
            builder.AddCylinder(Point(2 * MathF.PI * segment / segments), Point(2 * MathF.PI * (segment + 1) / segments), thickness, 6, true, true);
        }
    }

    private static bool AffectsSelectionAdornment(SceneNode changed, GameProject project)
    {
        var nodes = GameProjectStore.Flatten(project.Workspace.Children);
        foreach (var box in nodes.Where(node => node.Type is ("SelectionBox" or "SelectionSphere") && node.Visible || LocalHandleAdornmentData.IsLocalAdornment(node)))
        {
            if (box.Adornee == changed.Id) return true;
            var target = nodes.FirstOrDefault(node => node.Id == box.Adornee);
            if (target?.Type == "Model" && GameProjectStore.Flatten(target.Children).Any(node => node.Id == changed.Id)) return true;
            if (changed.Type == "Model" && GameProjectStore.Flatten(changed.Children).Any(node => node.Id == box.Adornee)) return true;
        }
        return false;
    }

    private static bool TryGetSelectionBounds(SceneNode target, out Vector3 size, out Transform3D transform)
    {
        size = Vector3.Zero;
        transform = Transform3D.Identity;
        if (SceneNodeTypes.IsBasePart(target))
        {
            size = new Vector3(Math.Max(.01f, target.Size[0]), Math.Max(.01f, target.Size[1]), Math.Max(.01f, target.Size[2]));
            transform = TransformFor(target, false);
            return true;
        }
        if (target.Type != "Model") return false;
        var parts = GameProjectStore.Flatten(target.Children).Where(SceneNodeTypes.IsBasePart).ToArray();
        if (parts.Length == 0) return false;
        var minimum = new Point3D(double.PositiveInfinity, double.PositiveInfinity, double.PositiveInfinity);
        var maximum = new Point3D(double.NegativeInfinity, double.NegativeInfinity, double.NegativeInfinity);
        foreach (var part in parts)
        {
            var partTransform = TransformFor(part);
            foreach (var x in new[] { -.5, .5 })
            foreach (var y in new[] { -.5, .5 })
            foreach (var z in new[] { -.5, .5 })
            {
                var point = partTransform.Transform(new Point3D(x, y, z));
                minimum = new Point3D(Math.Min(minimum.X, point.X), Math.Min(minimum.Y, point.Y), Math.Min(minimum.Z, point.Z));
                maximum = new Point3D(Math.Max(maximum.X, point.X), Math.Max(maximum.Y, point.Y), Math.Max(maximum.Z, point.Z));
            }
        }
        size = new Vector3((float)(maximum.X - minimum.X), (float)(maximum.Y - minimum.Y), (float)(maximum.Z - minimum.Z));
        transform = new TranslateTransform3D((minimum.X + maximum.X) / 2, (minimum.Y + maximum.Y) / 2, (minimum.Z + maximum.Z) / 2);
        return true;
    }

    private void RefreshForceFields(GameProject project)
    {
        foreach (var shield in forceFieldVisuals.Values) viewport.Items.Remove(shield);
        forceFieldVisuals.Clear();
        hasVisibleForceFields = false;

        void Visit(SceneNode parent)
        {
            foreach (var forceField in parent.Children.Where(child => child.Type == "ForceField" && child.Enabled && child.Visible))
            {
                var protectedParts = parent.Type == "Model"
                    ? GameProjectStore.Flatten(parent.Children).Where(SceneNodeTypes.IsBasePart).ToArray()
                    : SceneNodeTypes.IsBasePart(parent) ? [parent] : [];
                if (protectedParts.Length == 0) continue;
                var center = parent.Type == "Model" ? SceneModelService.GetPivot(parent) : parent.Position;
                var centerVector = new Vector3(center[0], center[1], center[2]);
                var radius = protectedParts.Max(part => Vector3.Distance(centerVector, new Vector3(part.Position[0], part.Position[1], part.Position[2]))
                    + .5f * new Vector3(part.Size[0], part.Size[1], part.Size[2]).Length()) + .35f;
                var builder = new MeshBuilder();
                builder.AddSphere(Vector3.Zero, radius, 24, 16);
                var shield = new MeshGeometryModel3D
                {
                    Geometry = builder.ToMeshGeometry3D(),
                    Material = new PhongMaterial
                    {
                        DiffuseColor = new Color4(.28f, .62f, 1f, .16f),
                        EmissiveColor = new Color4(.04f, .12f, .24f, 1),
                        SpecularColor = new Color4(.8f, .9f, 1f, 1)
                    },
                    Transform = new TranslateTransform3D(center[0], center[1], center[2]),
                    IsTransparent = true,
                    IsHitTestVisible = false,
                    IsThrowingShadow = false
                };
                forceFieldVisuals[forceField.Id] = shield;
                viewport.Items.Add(shield);
                hasVisibleForceFields = true;
            }
            foreach (var child in parent.Children.Where(child => child.Type != "ForceField")) Visit(child);
        }
        Visit(project.Workspace);
    }

    private static System.Windows.Media.Color ParseHighlightColor(string value, float transparency, System.Windows.Media.Color fallback)
    {
        System.Windows.Media.Color color;
        try { color = (System.Windows.Media.Color)ColorConverter.ConvertFromString(value); }
        catch { color = fallback; }
        return System.Windows.Media.Color.FromArgb((byte)Math.Round(color.A * (1 - Math.Clamp(transparency, 0, 1))), color.R, color.G, color.B);
    }

    private static Transform3D HighlightTransformFor(SceneNode node)
    {
        var transform = new Transform3DGroup();
        transform.Children.Add(new ScaleTransform3D(1.005, 1.005, 1.005));
        transform.Children.Add(TransformFor(node));
        return transform;
    }

    private void RefreshSkybox(SceneNode workspace, GameProject project)
    {
        foreach (var visual in skyboxVisuals) viewport.Items.Remove(visual.Model);
        skyboxVisuals.Clear();
        var sky = project.Lighting.Children.FirstOrDefault(node => node.Type == "Sky");
        foreach (var face in SkyboxFaces)
        {
            static string FacePath(SceneNode node, string property) => property switch
            {
                "SkyboxFront" => node.SkyboxFront,
                "SkyboxBack" => node.SkyboxBack,
                "SkyboxLeft" => node.SkyboxLeft,
                "SkyboxRight" => node.SkyboxRight,
                "SkyboxTop" => node.SkyboxTop,
                "SkyboxBottom" => node.SkyboxBottom,
                _ => string.Empty
            };
            var relativePath = sky is null ? string.Empty : FacePath(sky, face.Property);
            if (string.IsNullOrWhiteSpace(relativePath)) relativePath = FacePath(workspace, face.Property);
            if (string.IsNullOrWhiteSpace(relativePath)) continue;
            var path = ResolveTexture(project, relativePath);
            if (!File.Exists(path)) continue;
            try
            {
                ValidateImageFile(path);
                var builder = new MeshBuilder();
                builder.AddQuad(new Vector3(-2500, -2500, 0), new Vector3(2500, -2500, 0), new Vector3(2500, 2500, 0), new Vector3(-2500, 2500, 0));
                var visual = new MeshGeometryModel3D
                {
                    Geometry = builder.ToMeshGeometry3D(),
                    Material = new PhongMaterial { DiffuseMap = TextureModel.Create(path), DiffuseColor = new Color4(1, 1, 1, 1), SpecularColor = new Color4(0, 0, 0, 1) },
                    IsThrowingShadow = false,
                    IsHitTestVisible = false,
                    CullMode = SharpDX.Direct3D11.CullMode.None
                };
                skyboxVisuals.Add((visual, face.Direction, face.Pitch, face.Yaw));
                viewport.Items.Add(visual);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or NotSupportedException or ArgumentException or InvalidOperationException or FormatException or FileFormatException or SharpDX.SharpDXException)
            {
            }
        }
    }

    private void RefreshLighting(SceneNode lighting)
    {
        try { ambientLight.Color = (System.Windows.Media.Color)ColorConverter.ConvertFromString(lighting.Ambient); }
        catch { ambientLight.Color = Colors.Gray; }
        var background = Colors.Black;
        try { if (activeProject is not null) background = (System.Windows.Media.Color)ColorConverter.ConvertFromString(activeProject.Settings.Background); }
        catch { }
        var atmosphere = lighting.Children.FirstOrDefault(node => node.Type == "Atmosphere" && node.Enabled);
        if (atmosphere is not null)
        {
            try
            {
                var haze = (System.Windows.Media.Color)ColorConverter.ConvertFromString(atmosphere.Color);
                var decay = (System.Windows.Media.Color)ColorConverter.ConvertFromString(atmosphere.AtmosphereDecay);
                var decayBlend = (float)Math.Clamp(.12f + atmosphere.Glare * .025f + Math.Max(0, atmosphere.Offset) * .2f, 0, .55f);
                haze = System.Windows.Media.Color.FromRgb(
                    (byte)Math.Clamp(haze.R * (1 - decayBlend) + decay.R * decayBlend, 0, 255),
                    (byte)Math.Clamp(haze.G * (1 - decayBlend) + decay.G * decayBlend, 0, 255),
                    (byte)Math.Clamp(haze.B * (1 - decayBlend) + decay.B * decayBlend, 0, 255));
                var blend = (float)Math.Clamp(atmosphere.Density * .38f + atmosphere.Haze * .025f + atmosphere.Glare * .008f + atmosphere.Offset * .025f, 0, .72f);
                viewport.BackgroundColor = System.Windows.Media.Color.FromRgb(
                    (byte)Math.Clamp(background.R * (1 - blend) + haze.R * blend, 0, 255),
                    (byte)Math.Clamp(background.G * (1 - blend) + haze.G * blend, 0, 255),
                    (byte)Math.Clamp(background.B * (1 - blend) + haze.B * blend, 0, 255));
            }
            catch { viewport.BackgroundColor = background; }
        }
        else viewport.BackgroundColor = background;
        var solar = LightingSolarPath.TowardSun(lighting.ClockTime);
        var elevation = solar.Y;
        sunLight.Direction = new Vector3D(-solar.X, -Math.Max(.08, elevation), -solar.Z);
        var intensity = Math.Clamp(lighting.Brightness, 0, 8) * (elevation > 0 ? 1 : .12);
        sunLight.Color = System.Windows.Media.Color.FromScRgb(1, (float)intensity, (float)intensity, (float)intensity);
    }

    private void UpdateSkybox(Point3D cameraPosition)
    {
        foreach (var face in skyboxVisuals)
        {
            var center = ToVector(cameraPosition) + face.Direction * 1000;
            var transform = new Transform3DGroup();
            transform.Children.Add(new RotateTransform3D(new AxisAngleRotation3D(new Vector3D(1, 0, 0), face.Pitch)));
            transform.Children.Add(new RotateTransform3D(new AxisAngleRotation3D(new Vector3D(0, 1, 0), face.Yaw)));
            transform.Children.Add(new TranslateTransform3D(center.X, center.Y, center.Z));
            face.Model.Transform = transform;
        }
    }

    private void RefreshClouds(GameProject project)
    {
        foreach (var visual in cloudVisuals) viewport.Items.Remove(visual);
        cloudVisuals.Clear();
        if (project.Workspace.Children.FirstOrDefault(node => node.Type == "Terrain") is not { } terrain) return;
        foreach (var clouds in terrain.Children.Where(node => node.Type == "Clouds" && node.Enabled))
        {
            var cover = Math.Clamp(clouds.CloudCover, 0, 1);
            var density = Math.Clamp(clouds.CloudDensity, 0, 1);
            if (cover <= 0) continue;
            var count = Math.Clamp((int)MathF.Round(cover * 16), 1, 16);
            var builder = new MeshBuilder();
            for (var index = 0; index < count; index++)
            {
                var angle = index * 2.3999632f;
                var radius = 12 + (index % 4) * 7;
                var x = MathF.Cos(angle) * radius;
                var z = MathF.Sin(angle) * radius;
                var y = 38 + (index % 3) * 2.5f;
                var puffRadius = 5.5f + (index % 3) * 1.2f;
                builder.AddSphere(new Vector3(x, y, z), puffRadius, 12, 8);
                builder.AddSphere(new Vector3(x + puffRadius * .8f, y + .8f, z), puffRadius * .78f, 12, 8);
                builder.AddSphere(new Vector3(x - puffRadius * .75f, y - .2f, z + .5f), puffRadius * .7f, 12, 8);
            }
            System.Windows.Media.Color color;
            try { color = (System.Windows.Media.Color)ColorConverter.ConvertFromString(clouds.Color); }
            catch { color = Colors.White; }
            var alpha = Math.Clamp(.16f + density * .43f, .12f, .62f);
            var model = new MeshGeometryModel3D
            {
                Geometry = builder.ToMeshGeometry3D(),
                Material = new PhongMaterial
                {
                    DiffuseColor = new Color4(color.R / 255f, color.G / 255f, color.B / 255f, alpha),
                    EmissiveColor = new Color4(color.R / 255f * .18f, color.G / 255f * .18f, color.B / 255f * .18f, 1),
                    SpecularColor = new Color4(0, 0, 0, 1)
                },
                IsThrowingShadow = false,
                IsHitTestVisible = false,
                IsTransparent = true
            };
            cloudVisuals.Add(model);
            viewport.Items.Add(model);
        }
        UpdateClouds(viewport.Camera is HelixToolkit.Wpf.SharpDX.PerspectiveCamera camera ? camera.Position : new Point3D());
    }

    private void UpdateClouds(Point3D cameraPosition)
    {
        foreach (var model in cloudVisuals)
            model.Transform = new TranslateTransform3D(cameraPosition.X, cameraPosition.Y, cameraPosition.Z);
    }

    private static readonly (string Property, Vector3 Direction, float Pitch, float Yaw)[] SkyboxFaces =
    [
        ("SkyboxFront", new Vector3(0, 0, 1), 0, 0),
        ("SkyboxBack", new Vector3(0, 0, -1), 0, 180),
        ("SkyboxLeft", new Vector3(-1, 0, 0), 0, -90),
        ("SkyboxRight", new Vector3(1, 0, 0), 0, 90),
        ("SkyboxTop", new Vector3(0, 1, 0), -90, 0),
        ("SkyboxBottom", new Vector3(0, -1, 0), 90, 0)
    ];

    private PhongMaterial MakeMaterial(SceneNode node)
    {
        if (node.Type == "Explosion")
        {
            var opacity = node.ExplosionAge < 0 ? .12f : Math.Clamp((.5f - node.ExplosionAge) * 1.5f, 0, .75f);
            return new PhongMaterial
            {
                DiffuseColor = new Color4(1, .55f, .12f, opacity),
                EmissiveColor = new Color4(.45f, .16f, .02f, 1),
                SpecularColor = new Color4(1, .85f, .55f, 1)
            };
        }
        System.Windows.Media.Color parsed;
        try
        {
            parsed = (System.Windows.Media.Color)ColorConverter.ConvertFromString(bodyColorOverrides.GetValueOrDefault(node.Id, node.Color));
        }
        catch { parsed = Colors.CornflowerBlue; }
        parsed = ApplyColorCorrection(parsed);
        if (SceneNodeTypes.IsBasePart(node) && activeProject is not null && viewport.Camera is HelixToolkit.Wpf.SharpDX.PerspectiveCamera camera)
        {
            var lighting = activeProject.Lighting;
            var fogDistance = Math.Max(1, lighting.FogEnd - lighting.FogStart);
            var cameraPosition = camera.Position;
            var dx = node.Position[0] - cameraPosition.X;
            var dy = node.Position[1] - cameraPosition.Y;
            var dz = node.Position[2] - cameraPosition.Z;
            var fog = Math.Clamp(((float)Math.Sqrt(dx * dx + dy * dy + dz * dz) - lighting.FogStart) / fogDistance, 0, 1);
            if (fog > 0)
            {
                try
                {
                    var fogColor = (System.Windows.Media.Color)ColorConverter.ConvertFromString(lighting.FogColor);
                    parsed = System.Windows.Media.Color.FromArgb(parsed.A,
                        (byte)Math.Clamp(parsed.R * (1 - fog) + fogColor.R * fog, 0, 255),
                        (byte)Math.Clamp(parsed.G * (1 - fog) + fogColor.G * fog, 0, 255),
                        (byte)Math.Clamp(parsed.B * (1 - fog) + fogColor.B * fog, 0, 255));
                }
                catch { }
            }
        }
        var bloomStrength = GetBloomStrength(parsed);
        var red = parsed.R / 255f;
        var green = parsed.G / 255f;
        var blue = parsed.B / 255f;
        var specular = node.Material switch
        {
            "Metal" or "CorrodedMetal" or "DiamondPlate" => .8f,
            "Foil" => .9f,
            "Glass" or "Ice" or "Glacier" => .65f,
            "Plastic" or "SmoothPlastic" => .14f,
            _ => .03f
        };
        specular += (1 - specular) * Math.Clamp(node.Reflectance, 0, 1);
        return new PhongMaterial
        {
            DiffuseColor = new Color4(red, green, blue, parsed.A / 255f * (1 - EffectiveTransparency(node))),
            SpecularColor = new Color4(specular, specular, specular, 1),
            SpecularShininess = node.Reflectance > 0
                ? 24 + 128 * Math.Clamp(node.Reflectance, 0, 1)
                : node.Material is "Metal" or "CorrodedMetal" or "DiamondPlate" or "Foil" or "Glass" or "Ice" or "Glacier" ? 100 : 24,
            EmissiveColor = node.Material == "Neon"
                ? new Color4(red * (.5f + bloomStrength), green * (.5f + bloomStrength), blue * (.5f + bloomStrength), 1)
                : new Color4(red * bloomStrength, green * bloomStrength, blue * bloomStrength, 1)
        };
    }

    private void RefreshFogMaterials()
    {
        if (activeProject is null || visuals.Count == 0 || viewport.Camera is not HelixToolkit.Wpf.SharpDX.PerspectiveCamera camera) return;
        var cameraPosition = camera.Position;
        var lighting = activeProject.Lighting;
        if (lastFogCameraPosition is { } previousCamera
            && lastFogColor == lighting.FogColor
            && lastFogStart == lighting.FogStart
            && lastFogEnd == lighting.FogEnd
            && (cameraPosition - previousCamera).LengthSquared < .0625)
            return;
        lastFogCameraPosition = cameraPosition;
        lastFogColor = lighting.FogColor;
        lastFogStart = lighting.FogStart;
        lastFogEnd = lighting.FogEnd;
        var nodes = GameProjectStore.Flatten(activeProject.Workspace.Children).ToDictionary(node => node.Id, StringComparer.Ordinal);
        foreach (var (id, visual) in visuals)
        {
            if (!nodes.TryGetValue(id, out var node) || !SceneNodeTypes.IsBasePart(node)
                || !string.IsNullOrWhiteSpace(node.Texture)
                || node.Children.Any(SceneNodeTypes.IsSurfaceAppearance)
                || visual.Material is not PhongMaterial)
                continue;
            visual.Material = MakeMaterial(node);
        }
    }

    private float GetBloomStrength(System.Windows.Media.Color color)
    {
        if (activeProject is null) return 0;
        var camera = activeProject.Workspace.Children.FirstOrDefault(node => node.Type == "Camera");
        var luminance = .2126f * color.R / 255f + .7152f * color.G / 255f + .0722f * color.B / 255f;
        var remaining = 1f;
        foreach (var effect in activeProject.Lighting.Children.Concat(camera?.Children ?? [])
                     .Where(node => node.Type == "BloomEffect" && node.Enabled && node.EffectSize > 0))
        {
            var threshold = Math.Clamp(effect.BloomThreshold, 0, 2);
            if (luminance <= threshold) continue;
            var range = Math.Max(.001f, 1 - threshold);
            var contribution = Math.Clamp(effect.BloomIntensity, 0, 1)
                * Math.Clamp((luminance - threshold) / range, 0, 1)
                * Math.Clamp(effect.EffectSize / 24f, 0, 1.5f) * .35f;
            remaining *= 1 - Math.Clamp(contribution, 0, .85f);
        }
        return 1 - remaining;
    }

    private System.Windows.Media.Color ApplyColorCorrection(System.Windows.Media.Color color)
    {
        if (activeProject is null) return color;
        var camera = activeProject.Workspace.Children.FirstOrDefault(node => node.Type == "Camera");
        foreach (var effect in activeProject.Lighting.Children.Concat(camera?.Children ?? [])
                     .Where(node => node.Type == "ColorCorrectionEffect" && node.Enabled))
        {
            var tint = ParseColor(effect.TintColor);
            var red = color.R / 255f;
            var green = color.G / 255f;
            var blue = color.B / 255f;
            var luminance = .2126f * red + .7152f * green + .0722f * blue;
            var saturation = 1 + Math.Clamp(effect.ColorCorrectionSaturation, -1, 1);
            red = luminance + (red - luminance) * saturation;
            green = luminance + (green - luminance) * saturation;
            blue = luminance + (blue - luminance) * saturation;
            var contrast = 1 + Math.Clamp(effect.ColorCorrectionContrast, -1, 1);
            red = (red - .5f) * contrast + .5f + Math.Clamp(effect.Brightness, -1, 1);
            green = (green - .5f) * contrast + .5f + Math.Clamp(effect.Brightness, -1, 1);
            blue = (blue - .5f) * contrast + .5f + Math.Clamp(effect.Brightness, -1, 1);
            red *= tint.R / 255f;
            green *= tint.G / 255f;
            blue *= tint.B / 255f;
            color = System.Windows.Media.Color.FromArgb(color.A,
                (byte)Math.Clamp((int)MathF.Round(red * 255), 0, 255),
                (byte)Math.Clamp((int)MathF.Round(green * 255), 0, 255),
                (byte)Math.Clamp((int)MathF.Round(blue * 255), 0, 255));
        }
        return color;
    }

    private static System.Windows.Media.Color ParseColor(string value)
    {
        try { return (System.Windows.Media.Color)ColorConverter.ConvertFromString(value); }
        catch { return Colors.White; }
    }

    private static Transform3D TransformFor(SceneNode node, bool includeScale = true)
    {
        var transform = new Transform3DGroup();
        if (includeScale) transform.Children.Add(new ScaleTransform3D(node.Size[0], node.Size[1], node.Size[2]));
        transform.Children.Add(new RotateTransform3D(new AxisAngleRotation3D(new Vector3D(0, 0, 1), node.Rotation[2])));
        transform.Children.Add(new RotateTransform3D(new AxisAngleRotation3D(new Vector3D(1, 0, 0), node.Rotation[0])));
        transform.Children.Add(new RotateTransform3D(new AxisAngleRotation3D(new Vector3D(0, 1, 0), node.Rotation[1])));
        transform.Children.Add(new TranslateTransform3D(node.Position[0], node.Position[1], node.Position[2]));
        return transform;
    }

    private static Transform3D TransformForVisual(SceneNode node, GameProject project)
    {
        var transform = new Transform3DGroup();
        if (node.Type == "Part" && node.Children.FirstOrDefault(SceneNodeTypes.IsSpecialMesh) is { } specialMesh)
        {
            transform.Children.Add(new ScaleTransform3D(specialMesh.SpecialMeshScale[0], specialMesh.SpecialMeshScale[1], specialMesh.SpecialMeshScale[2]));
            transform.Children.Add(new TranslateTransform3D(specialMesh.SpecialMeshOffset[0], specialMesh.SpecialMeshOffset[1], specialMesh.SpecialMeshOffset[2]));
        }
        var parent = node.Type is "Decal" or "Texture" ? FindPartParent(project, node) : null;
        transform.Children.Add(SceneNodeTypes.IsAttachment(node) ? AttachmentTransformFor(node, project)
            : node.Type == "Explosion" ? new TranslateTransform3D(node.Position[0], node.Position[1], node.Position[2])
            : parent is null ? TransformFor(node) : TransformFor(parent));
        return transform;
    }

    private static float Degrees(float value) => (float)(value * Math.PI / 180);
    private static Vector3 ToVector(float[] values) => new(values[0], values[1], values[2]);
    private static Vector3 ToVector(Point3D point) => new((float)point.X, (float)point.Y, (float)point.Z);
    private static Vector3 LookDirection(float pitch, float yaw)
    {
        var p = Degrees(pitch); var y = Degrees(yaw);
        return new Vector3((float)(-Math.Cos(p) * Math.Sin(y)), (float)Math.Sin(p), (float)(-Math.Cos(p) * Math.Cos(y)));
    }

    private static MeshBuilder ReadObj(string path)
    {
        var vertices = new List<Vector3>();
        var builder = new MeshBuilder();
        foreach (var line in File.ReadLines(path))
        {
            var fields = line.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (fields.Length == 4 && fields[0] == "v" && float.TryParse(fields[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var x) && float.TryParse(fields[2], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var y) && float.TryParse(fields[3], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var z)) vertices.Add(new Vector3(x, y, z));
            if (fields.Length < 4 || fields[0] != "f") continue;
            var indices = fields.Skip(1).Select(part => { var index = int.Parse(part.Split('/')[0], System.Globalization.CultureInfo.InvariantCulture); return index < 0 ? vertices.Count + index : index - 1; }).ToArray();
            for (var index = 1; index < indices.Length - 1; index++) builder.AddTriangle(vertices[indices[0]], vertices[indices[index]], vertices[indices[index + 1]]);
        }
        return builder;
    }

    private static MeshBuilder ReadMeshAsset(string path, GameProject project, out GltfMeshReader.MaterialFactors? materialFactors)
    {
        if (Path.GetExtension(path).ToLowerInvariant() is ".glb" or ".gltf")
            return GltfMeshReader.Read(path, project, out materialFactors);
        materialFactors = null;
        return ReadObj(path);
    }

    private static string ResolveAsset(GameProject project, string relative)
    {
        return ResolveSafeAsset(project, relative);
    }

    private static string ResolveTexture(GameProject project, string relative)
    {
        return ResolveSafeAsset(project, relative);
    }

    private static string ResolveSafeAsset(GameProject project, string relative)
    {
        try { return GameProjectStore.GetSafeAssetFilePathInAssets(project, relative); }
        catch (Exception exception) when (exception is InvalidDataException or IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException) { return string.Empty; }
    }

    private void LoadImageAsset(MeshGeometryModel3D model, string path, SceneNode node)
    {
        if (!File.Exists(path)) return;
        try
        {
            ValidateImageFile(path);
            var material = MakeMaterial(node);
            material.DiffuseMap = TextureModel.Create(path);
            var tint = ApplyColorCorrection(Colors.White);
            material.DiffuseColor = new Color4(tint.R / 255f, tint.G / 255f, tint.B / 255f, 1 - EffectiveTransparency(node));
            model.Material = material;
        }
        catch { }
    }

    private static void ValidateImageFile(string path)
    {
        using var stream = File.OpenRead(path);
        var decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
        if (decoder.Frames.Count == 0 || decoder.Frames[0].PixelWidth <= 0 || decoder.Frames[0].PixelHeight <= 0)
            throw new InvalidDataException("The image asset has no decodable frames.");
    }

    private static void LoadMeshAsset(MeshGeometryModel3D model, string path)
    {
        if (!File.Exists(path)) return;
        try { model.Geometry = ReadObj(path).ToMeshGeometry3D(); }
        catch { }
    }
}

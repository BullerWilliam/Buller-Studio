#!/usr/bin/env bash
set -euo pipefail

here=$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)
dotnet_bin=$(command -v "${DOTNET:-dotnet}")
for name in RayMathSmoke BrickColorPaletteSmoke FloatCurveMathSmoke MarkerCurveMathSmoke EulerCurveMathSmoke MarkerJsonSmoke CFrameAxisAngleMathSmoke CFrameDirectionMathSmoke RotationCurveMathSmoke CurveCompletionSmoke PathfindingLabelSmoke GuiUDimTextSmoke GradientTransparencySmoke GradientColorSmoke ParticleSizeSequenceSmoke ParticleColorSequenceSmoke LiteralTextSmoke GuiIntegerTextSmoke LiteralNameSmoke AnimationNumericSmoke ModelBoundsMathSmoke MechanicalPropertySmoke InstancePivotMathSmoke PairedPropertySmoke HumanoidAccessoriesMathSmoke ModelUngroupSmoke AnimationTrackQueryMathSmoke ModelGroupSmoke AnimationHierarchyMathSmoke ScriptEditorDraftSmoke CurveAnimationMathSmoke ProjectFileWriterSmoke CompositeCurveMathSmoke ProjectExitSaveSmoke AssetImportSmoke AssetHistorySmoke HomeProjectOperationSmoke EditorBuildGuardSmoke GestureGuardSmoke InstanceAncestrySmoke InsertAutosaveSmoke ExplorerSelectionSmoke EditorCloneReferencesSmoke VectorGeometrySmoke EditorDeleteReferencesSmoke Region3GeometrySmoke EditorAssetAssignmentSmoke CanvasGroupModelSmoke EditorAnchorSelectionSmoke SunRaysModelSmoke EditorScaleGestureSmoke ModelTranslateMathSmoke EditorRotateGestureSmoke PivotToMathSmoke EditorMoveGestureSmoke WorldPivotMathSmoke CharacterQueryMathSmoke LightingClockMathSmoke CFrameMultiplyMathSmoke UDimArithmeticMathSmoke AttributeComponentsMathSmoke NumberSequenceEqualityMathSmoke ColorSequenceEqualityMathSmoke; do
    printf '\n== %s ==\n' "$name"
    "$dotnet_bin" run --project "$here/$name/$name.csproj" -c Release
done

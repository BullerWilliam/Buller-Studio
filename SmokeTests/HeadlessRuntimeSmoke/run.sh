#!/usr/bin/env bash
set -euo pipefail
here=$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)
core=(CFrameMultiplySmoke PivotToSmoke WorldPivotSmoke LightingClockSmoke CharacterQuerySmoke ModelTranslateSmoke ObjectValueSmoke ObjectValueCloneReloadSmoke UDimArithmeticSmoke AttributeComponentsSmoke)
extended=(InstanceHierarchySmoke ServiceLookupSmoke Region3Smoke RaySmoke ModelBoundingBoxSmoke InstancePivotSmoke CanvasGroupSmoke SunRaysSmoke NumberPoseSmoke AnimationHierarchySmoke AnimationTrackQuerySmoke HumanoidAccessoriesSmoke Color3EqualitySmoke)
values=(CFrameAxisAngleSmoke CFrameFromMatrixSmoke CFrameObjectSpaceSmoke CFramePointWorldSmoke CFrameVectorWorldSmoke CFrameSmoke EulerRotationCurveSmoke RotationCurveSmoke SoundIdSmoke SoundPlaybackStateSmoke VectorDerivedSmoke BrickColorSmoke NumberSequenceEqualitySmoke ColorSequenceEqualitySmoke ComponentEqualitySmoke RectSmoke PhysicalPropertiesSmoke AxisFaceValueSmoke Color3ContrastSmoke MaskTweenInfoSmoke LuauTableLibrarySmoke LuauMathStringLibrarySmoke LuauBitTableMoveSmoke LuauTableIterationSmoke LuauUtf8LibrarySmoke LuauStringPackSmoke LuauBufferNumericSmoke LuauVectorLibrarySmoke LuauBufferBitsSmoke LuauMathNoiseSmoke LuauBufferVectorSmoke LuauTableFreezeSmoke LuauDebugLibrarySmoke LuauEnvironmentSmoke LuauByteStringSmoke LuauMathValidationSmoke LuauMathRandomSmoke RandomDatatypeSmoke RandomShuffleVectorSmoke DateTimeDatatypeSmoke IntegerVectorDatatypeSmoke PathWaypointDatatypeSmoke DateTimeFormattingSmoke DockWidgetInfoDatatypeSmoke LuauMathDecompositionSmoke LuauMathExtremaSmoke LuauStringAsciiCaseSmoke LuauNewProxySmoke LuauToNumberSmoke LuauOsTimeSmoke LuauOsDateSmoke SharedTableDatatypeSmoke RobloxUtf8TextSmoke ObjectContentDatatypeSmoke SharedTableValueCopySmoke CatalogSearchParamsSmoke InstanceHandleDatatypeSmoke LuauOsClockDifferenceSmoke LuauStringFormatAnySmoke DateTimeChineseFormattingSmoke LocalEnumIntrospectionSmoke CFrameLerpSmoke CFrameOrthonormalizeSmoke CFrameTranslationOperatorsSmoke VectorLegacyFuzzySmoke CFrameEqualityAliasesSmoke)
authoring=(FloatCurveSmoke MarkerCurveSmoke Vector3CurveSmoke CompositeCurveSmoke CurveAnimationSmoke MarkerSmoke TextBoxFocusSmoke TextColor3Smoke SeatDisabledSmoke AdornmentVisibleSmoke AdornmentMetadataSmoke LocalizationTableSmoke TeleportOptionsSmoke DepthOfFieldSmoke ColorGradingEffectSmoke ExperienceInviteOptionsSmoke DataStoreMetadataOptionsSmoke DataStoreReadOptionsSmoke DialogAuthoringSmoke LegacyAnnouncementSmoke AudioSearchParamsSmoke ChatMessagePropertiesSmoke FaceControlsSmoke GetTextBoundsParamsSmoke HapticEffectSmoke AvatarDescriptionPartsSmoke ValueCurveSmoke LocalizationEntryEditsSmoke HumanoidDescriptionSmoke PoseCFrameSmoke CharacterMeshSmoke Path2DSmoke LocalizationEntryIdentitySmoke InputActionLocalSmoke StyleAuthoringSmoke IKControlAuthoringSmoke LocalAudioGraphSmoke AvatarRulesAuthoringSmoke LocalActorSmoke StyleDeriveSmoke MaterialAuthoringSmoke LocalAudioDynamicsSmoke ControllerPartSensorSmoke AnimationConstraintAuthoringSmoke LocalControllerFamilySmoke LocalHandleAdornmentSmoke LocalRadialAdornmentSmoke LocalAudioSpectralSmoke LocalAudioChannelsSmoke LocalPolygonAdornmentSmoke LocalMakeupDescriptionSmoke LocalWireframeAdornmentSmoke LocalSpatialAudioSmoke LocalSurfaceSelectionSmoke LocalImageAdornmentSmoke LocalWrapAuthoringSmoke LocalAudioFilterSmoke LocalPartHandlesSmoke LocalHumanoidRigDescriptionSmoke LocalDragDetectorSmoke LocalAudioModulationSmoke LocalDigitsRigDescriptionSmoke)
lifecycle=(BindableLifecycleSmoke ModuleLifecycleSmoke ConstrainedValuesRuntimeSmoke RemoteEventRuntimeSmoke)
services=(CollectionTagLifecycleSmoke RunServiceFrameSmoke SimulatedInputSmoke TweenLifecycleSmoke AttachmentFrameSmoke AttachmentLegacyFrameSmoke WorldRaycastSmoke PathfindingRuntimeSmoke TaskSchedulerSmoke OverlapQuerySmoke TouchConnectionSmoke DebrisLifecycleSmoke AssemblyImpulseSmoke GuiSignalConnectionSmoke InteractionSignalConnectionSmoke ToolConnectionSmoke HumanoidSignalConnectionSmoke PropertySignalConnectionSmoke AnimationTrackConnectionSmoke LogServiceSmoke DetachedConstructorSmoke EncodingServiceSmoke LocalTranslatorSmoke LocalMemoryQueueSmoke LocalStatsSmoke InputDeviceStateSmoke GlobalCollectionTagsSmoke DataModelHierarchySmoke TweenServiceApiSmoke HapticServiceSmoke LocalContentProviderSmoke ExactSubclassInheritanceSmoke LocalEditableImageSmoke LocalAnimationClipProviderSmoke WorkspaceServerClockSmoke LocalMemoryHashMapSmoke LogServiceClearOutputSmoke LocalizationServiceEntriesSmoke LightingSunDirectionSmoke LocalTextServiceSmoke LocalMessagingServiceSmoke LightingChangedSmoke LocalTestServiceSmoke RunServicePreAnimationSmoke ProximityPromptServiceSignalsSmoke LocalDataStoreServiceSmoke LogServiceStructuredSmoke LocalReflectionServiceSmoke PlayerFrameOnceSmoke LocalGuiServiceSmoke ContentProviderSignalsSmoke LocalOrderedDataStoreSmoke UserInputTextFocusSignalsSmoke UserInputWindowFocusSmoke LocalMemorySortedMapSmoke LocalScriptContextSmoke LocalPlayerIdentitySmoke UserInputJumpRequestSmoke LocalCharacterLifecycleSmoke AnimatorAnimationPlayedSmoke LocalGuiHitTestSmoke LocalSharedTableRegistrySmoke TeamMembershipSignalsSmoke InputActionLabelSmoke LocalGamepadStateSmoke ClickDetectorRightMouseClickSmoke LocalFindPathAsyncSmoke LocalGuiAbsoluteGeometrySmoke LocalPreferredInputSmoke LocalLegacyGuiTweenSmoke LocalRenderCameraCFrameSmoke LocalScrollGeometrySmoke LocalWorldToViewportPointSmoke QueryDescendantsSmoke LocalGuiTextMetricsSmoke LocalNamedLoggerSmoke LocalReducedMotionSmoke QueryPseudoSelectorsSmoke LocalGuiRotationSmoke HumanoidRunningSignalSmoke LocalMouseIconSmoke LocalTextBoxSelectionSmoke QueryNumericSelectorsSmoke LocalHumanoidAirStateSignalsSmoke LocalGuiPointerSignalsSmoke LocalHumanoidSeatedSignalSmoke LocalGuiInteractionStateSmoke LocalGuiSizeConstraintSmoke LocalHumanoidRelativeFloorVelocitySmoke LocalAutoButtonColorSmoke LocalGuiInputSignalsSmoke LocalSpatialMixedFiltersSmoke LocalHumanoidMoveVelocitySmoke LocalGuiLayoutGeometrySmoke LocalSpatialToleranceBruteForceSmoke LocalTweenSmoothDampSmoke LocalGuiSecondaryActivationSmoke BasePartCFrameTransformSmoke LocalGridPlacementSmoke LocalContextToolSignalsSmoke TweenCFrameTransformSmoke LocalTextAlignmentSmoke LocalDataStoreListingSmoke LocalDataStoreKeysSmoke TweenRectUDimSmoke LocalGuiFontSmoke TweenPendingPropertySmoke LocalDataStoreVersionsSmoke LocalGuiDragAxisSmoke LocalDataStoreTimeQuerySmoke SequenceConstructorSmoke LocalTextStrokeSmoke LocalToolIconSmoke LuauBit32SemanticsSmoke LuauTableUnpackRangesSmoke LocalImageSamplingSmoke LocalGamepadCapabilitiesSmoke LocalTextChatCommandSmoke LuauStringRangeSemanticsSmoke LocalTextBoxWrapSmoke LocalAccessoryAttachSmoke LocalActiveAnimationSmoke LuauStringFormatIntegerSmoke LocalScrollBarTransparencySmoke MixedAngleWeldPhysicsSmoke LocalOrderedBatchGetSmoke LocalTextTruncateSmoke LocalGlobalDataStoreSmoke LuauPatternSemanticsSmoke LocalPlaceholderColorSmoke LocalListWrapSmoke LocalSoundListenerSmoke LuauTableMutatorSemanticsSmoke LocalTextLineHeightSmoke LocalJointCFrameSmoke LuauStringFormatBytesSmoke LocalTextBoxSelectionSignalsSmoke LocalAudioStreamTransportSmoke LuauTableConcatSemanticsSmoke LocalListItemAlignmentSmoke LocalKeyCodeLabelSmoke LuauTableSortSemanticsSmoke LocalPageNavigationSmoke LuauDebugNativeInfoSmoke LocalPhysicsFpsSmoke LocalMotorSmoke LocalGuiBorderModeSmoke LuauStringFormatFloatSmoke LocalOpaqueImageContentSmoke LocalTextChannelWindowSmoke LuauVectorScalarCoercionSmoke LocalPngImageContentSmoke RobloxGlobalClocksSmoke LocalAnimationPlayerSmoke LocalListFlexDistributionSmoke LocalGuiNotificationSmoke RobloxSharedGlobalSmoke RobloxLegacySchedulerSmoke LocalPlayerLocaleSmoke LocalTerrainRegionSmoke LocalTextDirectionSmoke LocalPageVisibilitySignalsSmoke RobloxStatsVectorRawSmoke LocalSoundCopySmoke LocalAudioAnalyzerSmoke LocalScrollBarColorSmoke RobloxPrintWarnSmoke LuauSelectSemanticsSmoke LocalPhysicsAwakeSmoke LocalGuiImageLoadedSmoke LocalStarterGearSmoke UserInputPointerActionSmoke LocalRichTextSmoke LuauRawIterationSmoke LocalCanonicalTerrainSmoke LuauMathElementarySmoke LocalScrollBarPositionSmoke LocalCollectionQuerySmoke LocalPageWheelSmoke LocalHumanoidEquipToolSmoke LocalAnimatedImageQuerySmoke)
allowed=("${core[@]}" "${extended[@]}" "${values[@]}" "${authoring[@]}" "${lifecycle[@]}" "${services[@]}")
if (( $# == 1 )) && [[ "$1" == "--list" ]]; then
    printf '%s\n' "${allowed[@]}"
    exit 0
fi
if (( $# == 0 )); then
    set -- "${core[@]}"
elif (( $# == 1 )) && [[ "$1" == "--extended" ]]; then
    set -- "${extended[@]}"
elif (( $# == 1 )) && [[ "$1" == "--values" ]]; then
    set -- "${values[@]}"
elif (( $# == 1 )) && [[ "$1" == "--authoring" ]]; then
    set -- "${authoring[@]}"
elif (( $# == 1 )) && [[ "$1" == "--lifecycle" ]]; then
    set -- "${lifecycle[@]}"
elif (( $# == 1 )) && [[ "$1" == "--services" ]]; then
    set -- "${services[@]}"
fi
for fixture in "$@"; do
    valid=false
    for candidate in "${allowed[@]}"; do
        if [[ "$candidate" == "$fixture" ]]; then valid=true; break; fi
    done
    if [[ "$valid" != true ]]; then
        printf 'Unsupported headless fixture: %s\n' "$fixture" >&2
        exit 2
    fi
    if [[ ! -f "$here/../$fixture/Program.cs" ]]; then
        printf 'Missing fixture: %s\n' "$fixture" >&2
        exit 2
    fi
done
dotnet_bin=$(command -v "${DOTNET:-dotnet}")
for fixture in "$@"; do
    output="$here/bin/headless/$fixture"
    printf '\n== %s (headless runtime) ==\n' "$fixture"
    "$dotnet_bin" build "$here/HeadlessRuntimeSmoke.csproj" -c Release -p:Fixture="$fixture" -p:NuGetAudit=false --ignore-failed-sources -v:q -o "$output"
    "$dotnet_bin" "$output/Headless$fixture.dll"
    printf 'PASS: %s\n' "$fixture"
done

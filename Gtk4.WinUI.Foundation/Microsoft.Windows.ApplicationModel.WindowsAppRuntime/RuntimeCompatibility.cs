using System.Collections.Generic;

namespace Microsoft.Windows.ApplicationModel.WindowsAppRuntime;

/// <summary>A Windows App SDK servicing behaviour change that an app can switch off.</summary>
public enum RuntimeCompatibilityChange
{
	None = 0,
	ItemTemplateWrapper_RecyclePoolLeak = 61574373,
	Animation_FixImplicitHideAnimationCrash = 61760863,
	TitleBar_ContentDragRegions = 61831627,
	Popup_WindowedPopupOverrideScale = 61847252,
	UIAffinityReleaseQueue_PauseDispatchDuringCleanup = 61855278,
	GetModuleHandle_FixAmbiguousModuleLookup = 62040515,
	PackageManager_FixCrash = 62056332,
	ModelInitialization_GetReadyStateAvailabilityGuard = 62056572,
	WindowsML_MultiEpPerPackage = 62083086,
	LanguageModelInsights_GetPartialResultLatency = 62100233,
	WindowsML_FrameworkEpEnumeration = 62100797,
	WindowsML_EpSelectionMode = 62100876,
	UniformGridLayout_GetItemsPerLineDivideByZero = 62147120,
	ApplicationData_GetForUnpackaged = 61684930,
	InputPointerSource_PointerCancelCrashFix = 61854090,
	RenderTargetBitmap_PreCommitCrashOnTreeLeave = 62216616,
	ScrollView_HideIndicatorsTimerUseAfterFree = 62255131,
	ThemeSettings_OffThreadDestructorFix = 62276145,
	MRTCore_SparsePackagedPriFallback = 62382643,
	GetPeerPrivate_UseAfterFree = 62422195,
	WindowsMLFlatCCatalog_CallbackStringOwnership = 62440888,
	WindowsML_ComRundownFix = 62440888,
	WindowsML_ComInitializationFix = 62440888,
	CPopupRoot_ReplayPointerUpdateCrash = 62393567,
	XamlIslandRoot_UiaTeardownReentrancyCrash = 62406051,
	ModernCollectionBasePanel_StaleViewportAnchorRecycle = 62434240,
	Popup_RemoveChildIdempotentWhenClosing = 62434371,
	UIAWindow_PauseNewDispatchOnDisconnectProviders = 62434372,
	CascadingMenuHelper_DelayOpenTimerTickAfterUnload = 62434373,
	AcrylicBrush_InitializePropertyInMarkup = 62471884,
	Xaml_ReserveVectorSpace = 62542953,
	XamlUICommand_LightweightBindings = 62639407,
	Xaml_DefaultStyleOptimizations = 62644600,
	Xaml_ThemeResourceUseResourceKeys = 62645877,
	Xaml_FasterResourceDictionary = 62646974,
	Xaml_CachedTypeChecks = 62659855,
	Xaml_FasterXbfIntLoading = 62673714,
	Xaml_ActivationFactoryFastPaths = 62676756,
	XamlUICommand_SkipEmptyKeyboardAcceleratorBinding = 62676766,
	Xaml_ReduceThemeResourceLookupHashing = 62676773,
	RefreshRateInfo_RemovePowerNotification = 62688041,
	ApplicationData_GetForUnpackaged_LocalSettings = 62698635,
	CustomMetadataTypes_InvalidateUseAfterFree = 62724527,
	CPopup_OpenSetFocusReentrancy = 62724733,
	MediaPlayerPresenter_DeviceLostCrash = 62724906,
	HWBuildGlyphRunTextures_DeviceGuardScope = 62725196,
	FocusRectManager_FindFocusRectHostCrash = 62725364,
	Xaml_EagerDeviceRemovedEventRegistration = 62726703,
	XamlSettings_OptionalChangesApi = 62738389,
	UniversalBGTask_RunCrash = 62755661,
	Xaml_OptimizedCommandBarInitialization = 62759377,
	Flyout_SidePlacementFlipUpAlignmentFix = 62771256,
	LanguageModel_StructuredJsonOutput = 62774942,
	Xaml_OptimizedCommandBarFlyoutUpdateCommands = 62776273,
	XamlInit_GetMuxVersionCompileTime = 62779870,
	Xaml_IconNoGridOptimization = 62784965,
	UniformGridLayoutFlowLayout_OnItemsChangedNullLayoutStateCrash = 62786355,
	Xaml_DeferStylePropertySetters = 62789076,
	Xaml_LoadDeferredResourceOptimization = 62818033,
	Xaml_DeferContextFlyoutInit = 62833838,
	Xaml_DelayApplyStylesAfterCreationComplete = 62847209,
	Xaml_ReserveTrackerCollectionSpace = 62849414,
	WindowsML_ExecutionProviderEnumerationUpdate = 62865780,
	CompositionEngine_API = 62917618,
	WindowsServices_GetKeyboardModifiersStateRace = 62927180,
	VideoSuperResolution_HardwareDetection = 62934326,
	InputPointerSource_DepartingScrollInputCrashFix = 62785439,
	StoragePickers_RestoreFocusAfterDialogCloses = 63006068,
	ResourceManager_RestoreDefaultFallbackPath = 63048673,
	InputPointerSource_OSHaptics = 63096865,
	WindowsAppRuntime_BaseDirectoryIsolation = 63098302,
	AppContentSearchNewAPI_LafCheck = 63264582,
	LanguageModel_LanguageDetectionStatus = 63293066,
	PointerInputProcessor_ReleaseCaptureOnDisposedIsland = 62943243,
	NavigationView_UpdatePaneLayoutNegativeMaxHeight = 62995866,
	PointerPositionPropertySet_UpdateWhilePressed = 62998965,
	NavigationViewItem_DeferredFlyoutShowStaleState = 63007686,
	KeyboardAccelerator_OemKeyNoFailFast = 63417306,
	WindowsXamlManager_ActivationFactoryCacheResetRace = 63435928,
	CommandBar_SpuriousOverflowButtonAtFractionalScale = 63435929,
	CompositionEngine_SwitcherSeptemberFixes = 63494532,
	AppNotification_AppInstance_FixStackOverflowCrash = 61688595,
	Package_GetPackageFilePath = 62800606,
	InkCanvas_InkingSupport = 63503009,
	CCoreServices_InputServicesTeardownOrder = 63805144,
	AppLifecycle_GetInstancesProcessHandleFix = 63876312,
	DispatcherQueue_CaptureCallbackErrorContext = 63993469,
	ContentIsland_InitializationFailureCleanup = 64039911,
	SwitcherSystemBackdropBrushSupport = 64173443,
	SwitcherColdWrappingWUCToMUC = 64176041,
	LanguageModel_RemoveLimitedAccessFeatureRequirement = 64184211,
	VersionInfo_MissingInsightsResourceDll = 64191138,
	AIFabric_Tip_APIClassName_ReasonName = 64236972,
	ItemsView_InvalidBringIntoViewAnchor = 64290699,
	DispatcherQueueTimer_CaptureTickErrorContext = 64299104,
	InputPointerSource_SystemEngineDPIOffset = 64300276,
	WebView2_HandleMoveFocusInvalidArgument = 64312861,
	LanguageModel_LowRankAdapterCompatibility = 64234562,
	WinUI_TextCursorIndicatorForEmptyTextControl = 64380956,
	Xaml_OptimizeApplyStylesApplyTemplate = 64638252,
	LanguageModel_ResourceContentionErrors = 64780883,
	Window_DispatcherQueueAfterXamlShutdown = 64885475,
	LanguageModel_StreamingAndHostExitRecovery = 64913530,
	LanguageModelGpuSupport = 65019574,
	AIFabric_OcrCpuExecution = 65028598,
}

/// <summary>
/// The <see cref="RuntimeCompatibilityChange"/>s an app turns off and the servicing levels it pins. The real runtime
/// ships fixes of its native XAML and input stacks behind these flags; this layer has no such shipped behaviour to
/// switch, so <see cref="Apply"/> records the options (see <see cref="Current"/>) and changes no behaviour.
/// </summary>
public sealed class RuntimeCompatibilityOptions
{
	static readonly object _gate = new object();
	static RuntimeCompatibilityOptions? _current;

	public RuntimeCompatibilityOptions()
	{
	}

	public IList<RuntimeCompatibilityChange> DisabledChanges { get; } = new List<RuntimeCompatibilityChange>();

	public WindowsAppRuntimeVersion PatchLevel1 { get; set; }

	public WindowsAppRuntimeVersion PatchLevel2 { get; set; }

	/// <summary>The options of the last <see cref="Apply"/>, or null when none has been applied.</summary>
	internal static RuntimeCompatibilityOptions? Current
	{
		get
		{
			lock (_gate)
				return _current;
		}
	}

	/// <summary>Records the options; the layer has no compatibility change to switch, so no behaviour changes.</summary>
	public void Apply()
	{
		var copy = new RuntimeCompatibilityOptions { PatchLevel1 = PatchLevel1, PatchLevel2 = PatchLevel2 };
		foreach (var change in DisabledChanges)
			copy.DisabledChanges.Add(change);
		lock (_gate)
			_current = copy;
	}
}

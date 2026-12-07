using System.Text.RegularExpressions;

namespace Gtk4.Wpf.ProjectConverter;

/// <summary>
/// Finds references to WinRT namespaces that the Gtk4.WinUI layer does not implement, so that the build says so up
/// front instead of failing with a bare "namespace does not exist". The list is documented in
/// <c>docs/winui/unsupported-apis.md</c>; each rule is a namespace or a type, matched as a prefix on name segments.
/// </summary>
static partial class UnsupportedWinRtScanner
{
	public const string Code = "GTK4WINUI001";

	const string DocPath = "docs/winui/unsupported-apis.md";

	/// <summary>Namespace or type prefix and why it is out of reach. The longest matching prefix wins.</summary>
	internal static readonly (string Prefix, string Reason)[] Rules =
	{
		("Windows.Devices", "device APIs (Bluetooth, geolocation, sensors, USB) have no portable GTK equivalent; only Geopoint and BasicGeoposition of Geolocation and the keyboard, mouse and touch capabilities of Input are implemented"),
		("Windows.Media", "media capture and speech APIs are not implemented (MediaSource and MediaPlayer are)"),
		("Windows.Networking", "WinRT sockets, connectivity and push notifications are not implemented; use System.Net"),
		("Windows.Security.Credentials", "WinRT credentials and the credential locker are not implemented; use System.Security"),
		("Windows.Security.Authentication", "WinRT web authentication and account providers are not implemented"),
		("Windows.Security.Authorization", "app capability access is not implemented"),
		("Windows.Security.EnterpriseData", "enterprise data protection is not implemented"),
		("Windows.Security.ExchangeActiveSyncProvisioning", "device identity for Exchange ActiveSync is not implemented"),
		("Windows.Security.DataProtection", "user data protection is not implemented"),
		("Windows.Security.Cryptography.Certificates", "certificates are not implemented; use System.Security.Cryptography.X509Certificates"),
		("Windows.Security.Cryptography.DataProtection", "DataProtectionProvider is not implemented; use System.Security.Cryptography"),
		("Windows.Security.Cryptography.Core.SymmetricKeyAlgorithmProvider", "symmetric keys are not implemented; use System.Security.Cryptography"),
		("Windows.Security.Cryptography.Core.SymmetricAlgorithmNames", "symmetric keys are not implemented; use System.Security.Cryptography"),
		("Windows.Security.Cryptography.Core.AsymmetricKeyAlgorithmProvider", "asymmetric keys are not implemented; use System.Security.Cryptography"),
		("Windows.Security.Cryptography.Core.AsymmetricAlgorithmNames", "asymmetric keys are not implemented; use System.Security.Cryptography"),
		("Windows.Security.Cryptography.Core.KeyDerivationAlgorithmProvider", "key derivation is not implemented; use System.Security.Cryptography"),
		("Windows.Security.Cryptography.Core.KeyDerivationAlgorithmNames", "key derivation is not implemented; use System.Security.Cryptography"),
		("Windows.Security.Cryptography.Core.KeyDerivationParameters", "key derivation is not implemented; use System.Security.Cryptography"),
		("Windows.Web", "WinRT web and HTTP clients are not implemented; use System.Net.Http"),
		("Windows.Data.Html", "HtmlUtilities is not implemented"),
		("Windows.Data.Json.JsonError", "JsonError is not implemented"),
		("Windows.Data.Pdf", "PDF rendering is not implemented"),
		("Windows.Data.Text", "WinRT text segmentation and the Unicode character helpers are not implemented"),
		("Windows.Data.Xml.Xsl", "XsltProcessor is not implemented; use System.Xml.Xsl"),
		("Windows.Data.Xml.Dom.XmlDocumentType", "document types and DTD entities are not implemented; use System.Xml"),
		("Windows.Data.Xml.Dom.DtdEntity", "document types and DTD entities are not implemented; use System.Xml"),
		("Windows.Data.Xml.Dom.DtdNotation", "document types and DTD entities are not implemented; use System.Xml"),
		("Windows.Data.Xml.Dom.XmlEntityReference", "entity references are not implemented; use System.Xml"),
		("Windows.Data.Xml.Dom.XmlDomImplementation", "XmlDomImplementation is not implemented; use System.Xml"),
		("Windows.Globalization", "WinRT globalization types other than Language, ApplicationLanguages, the identifiers, DayOfWeek, the number formatters of NumberFormatting and the DateTimeFormatter family are not implemented; use System.Globalization"),
		("Windows.Gaming", "gaming and gamepad APIs are not implemented"),
		("Windows.Services", "Windows services (maps, store) are not implemented"),
		("Windows.Perception", "mixed reality APIs are not implemented"),
		("Windows.Management", "Windows management APIs are not implemented"),
		("Windows.Graphics.Imaging", "WinRT imaging (BitmapDecoder, SoftwareBitmap) is not implemented"),
		("Windows.Graphics.Printing", "the standard option details and print tickets are not implemented (PrintManager, PrintTask and the options are)"),
		("Windows.Graphics.Capture", "screen capture is not implemented"),
		("Windows.Graphics.Display", "display information is not implemented"),
		("Windows.Foundation.Metadata", "ApiInformation and the metadata attributes are not implemented"),
		("Windows.Foundation.Diagnostics", "WinRT diagnostics are not implemented"),
		("Windows.ApplicationModel.Background", "background tasks are not implemented"),
		("Windows.ApplicationModel.Contacts", "the contact store and pickers are not implemented; Contact is, with its names and pictures only"),
		("Windows.ApplicationModel.Email", "email is not implemented"),
		("Windows.ApplicationModel.Calls", "calls are not implemented"),
		("Windows.ApplicationModel.Chat", "chat is not implemented"),
		("Windows.ApplicationModel.Appointments", "appointments are not implemented"),
		("Windows.ApplicationModel.Store", "the Microsoft Store APIs are not implemented"),
		("Windows.ApplicationModel.Resources", "the WinRT resource loader is not implemented"),
		("Windows.ApplicationModel.Core", "CoreApplication is not implemented; use Microsoft.UI.Xaml.Application"),
		("Windows.ApplicationModel.AppService", "app services are not implemented"),
		("Windows.ApplicationModel.ExtendedExecution", "extended execution is not implemented"),
		("Windows.ApplicationModel.UserActivities", "user activities are not implemented"),
		("Windows.ApplicationModel.DataTransfer.ShareTarget", "sharing is not implemented"),
		("Windows.ApplicationModel.DataTransfer.DragDrop.Core", "CoreDragDropManager and the core drag and drop interop are not implemented; use UIElement.CanDrag, AllowDrop and StartDragAsync"),
		("Windows.ApplicationModel.DataTransfer.DataTransferManager", "the share contract is not implemented"),
		("Windows.Storage.AccessCache", "StorageApplicationPermissions are not implemented: paths stay valid, no token is needed"),
		("Windows.Storage.Search", "storage queries are implemented in part (QueryOptions, StorageFileQueryResult); folder and item query results, content indexing and query change tracking are not"),
		("Windows.Storage.Provider", "cloud file providers are not implemented; FileUpdateStatus is"),
		("Windows.System.Threading", "ThreadPoolTimer and the semaphores and mutexes are not implemented (ThreadPool is); use System.Threading"),
		("Windows.System.Power", "power state APIs are not implemented"),
		("Windows.System.Profile", "system profile APIs are not implemented"),
		("Windows.System.UserProfile", "only GlobalizationPreferences (read-only) and UserInformation (names and domain) are implemented; the other user profile APIs are not"),
		("Windows.System.RemoteSystems", "remote systems are not implemented"),
		("Windows.System.Diagnostics", "process diagnostics are not implemented; use System.Diagnostics"),
		("Windows.System.Display", "display requests are not implemented"),
		("Windows.UI.Notifications.Management", "the user notification listener is not implemented"),
		("Windows.UI.Notifications.Preview", "the toast occlusion preview is not implemented"),
		("Windows.UI.Notifications.ToastCollection", "toast collections are not implemented"),
		("Windows.UI.Notifications.ToastCollectionManager", "toast collections are not implemented"),
		("Windows.UI.Notifications.ToastNotificationManagerForUser", "per-user notification managers are not implemented; use ToastNotificationManager"),
		("Windows.UI.Notifications.TileFlyoutUpdater", "tile flyouts are not implemented"),
		("Windows.UI.StartScreen", "secondary tiles are not implemented (JumpList is, and never supported)"),
		("Windows.UI.Core", "CoreWindow and CoreDispatcher are not implemented; use DispatcherQueue"),
		("Windows.UI.Composition", "the UWP composition layer is not implemented"),
		("Windows.UI.Input", "UWP input types are not implemented; use Microsoft.UI.Input"),
		("Windows.UI.ViewManagement", "UISettings and ApplicationView are not implemented (AccessibilitySettings is)"),
		("Windows.UI.WebUI", "WebUI is not implemented"),
		("Windows.UI.Xaml", "this is UWP XAML; WinUI 3 uses Microsoft.UI.Xaml"),
		("Microsoft.Windows.AppLifecycle", "only part of the activation behaviour is implemented: only launch and protocol activations can be redirected between instances, and Restart restarts nothing"),
		("Microsoft.Windows.AppNotifications", "NotificationInvoked is never raised (no click activation); only title and body are shown on Linux and macOS"),
		("Microsoft.Windows.PushNotifications", "push notifications need the Windows Push Notification Service: PushNotificationManager.IsSupported() is false and CreateChannelAsync fails"),
		("Microsoft.Windows.BadgeNotifications", "only part of the badge notification API is implemented"),
		("Microsoft.Windows.Management.Deployment", "package deployment needs the Windows package manager: every operation fails with ERROR_NOT_SUPPORTED"),
		("Microsoft.Windows.Media.Capture", "there is no camera capture dialog: CameraCaptureUI.CaptureFileAsync completes with null, as when the user cancels"),
		("Microsoft.Windows.ApplicationModel.DynamicDependency", "PackageDependency.Create, CreateForSystem, GetFromId, GetFromIdForSystem and Add need the Windows package manager and throw ERROR_NOT_SUPPORTED"),
		("Microsoft.Windows.Security.AccessControl", "SecurityDescriptorHelpers builds app container security descriptors and is Windows only"),
		("Microsoft.Windows.ApplicationModel.Background", "background tasks are not implemented"),
		("Microsoft.Windows.ApplicationModel.Resources", "only part of the Windows App SDK resource manager is implemented"),
		("CommunityToolkit.WinUI", "the Windows Community Toolkit for WinUI binds the real Windows App SDK; its package is removed by the conversion"),
		("Microsoft.Xaml.Interactivity", "the WinUI XAML Behaviors package binds the real Windows App SDK; its package is removed by the conversion"),
		("Microsoft.Xaml.Interactions", "the WinUI XAML Behaviors package binds the real Windows App SDK; its package is removed by the conversion"),
		("Microsoft.Graphics.Canvas", "Win2D binds Direct2D and the real Windows App SDK; its package is removed by the conversion"),
	};

	/// <summary>
	/// Namespaces the layer implements in part. The namespace itself (a <c>using</c>) is not reported; a type
	/// below it is, through the rule, unless it is one of <see cref="ImplementedTypes"/>.
	/// </summary>
	internal static readonly string[] PartialNamespaces =
	{
		"Windows.Globalization",
		"Windows.Globalization.NumberFormatting",
		"Windows.Globalization.DateTimeFormatting",
		"Windows.System.UserProfile",
		"Windows.UI.Core",
		"Windows.ApplicationModel.Resources",
		"Windows.ApplicationModel.Core",
		"Microsoft.Windows.ApplicationModel.Resources",
		"Microsoft.Windows.AppLifecycle",
		"Microsoft.Windows.ApplicationModel.DynamicDependency",
		"Microsoft.Windows.Security.AccessControl",
		"Windows.Foundation.Metadata",
		"Windows.Graphics.Imaging",
		"Windows.Graphics.Printing",
		"Windows.Graphics.Printing.OptionDetails",
		"Microsoft.Windows.AppNotifications",
		"Microsoft.Windows.AppNotifications.Builder",
		"Microsoft.Windows.BadgeNotifications",
		"Windows.UI.StartScreen",
		"Windows.Media.Core",
		"Windows.Media.Playback",
		"Windows.Storage.Search",
		"Windows.System.Threading",
		"Windows.ApplicationModel.Contacts",
		"Windows.Devices.Geolocation",
		"Windows.Devices.Input",
		"Windows.Storage.Provider",
		"Windows.UI.ViewManagement",
	};

	/// <summary>
	/// Types the layer declares so that code compiles, but whose members fail on every platform; they stay reported
	/// although they are declared in a partly implemented namespace.
	/// </summary>
	internal static readonly string[] ReportedTypes =
	{
		"Microsoft.Windows.ApplicationModel.DynamicDependency.PackageDependency",
		"Microsoft.Windows.Security.AccessControl.SecurityDescriptorHelpers",
	};

	/// <summary>Types (or namespaces) below a rule's prefix that the layer implements, so they are not reported.</summary>
	internal static readonly string[] ImplementedTypes =
	{
		"Windows.System.Threading.ThreadPool",
		"Windows.System.Threading.WorkItemHandler",
		"Windows.System.Threading.WorkItemPriority",
		"Windows.System.Threading.WorkItemOptions",
		"Windows.ApplicationModel.Contacts.Contact",
		"Windows.Devices.Geolocation.AltitudeReferenceSystem",
		"Windows.Devices.Geolocation.BasicGeoposition",
		"Windows.Devices.Geolocation.Geopoint",
		"Windows.Devices.Geolocation.GeoshapeType",
		"Windows.Devices.Geolocation.IGeoshape",
		"Windows.Devices.Input.KeyboardCapabilities",
		"Windows.Devices.Input.MouseCapabilities",
		"Windows.Devices.Input.PenDevice",
		"Windows.Devices.Input.TouchCapabilities",
		"Windows.Storage.Provider.FileUpdateStatus",
		"Windows.UI.ViewManagement.AccessibilitySettings",
		"Windows.Globalization.NumberFormatting.INumberRounder",
		"Windows.Globalization.NumberFormatting.IncrementNumberRounder",
		"Windows.Globalization.NumberFormatting.RoundingAlgorithm",
		"Windows.Globalization.NumberFormatting.SignificantDigitsNumberRounder",
		"Windows.Storage.Search.QueryOptions",
		"Windows.Storage.Search.StorageFileQueryResult",
		"Windows.Storage.Search.IStorageQueryResultBase",
		"Windows.Storage.Search.FolderDepth",
		"Windows.Storage.Search.IndexerOption",
		"Windows.Storage.Search.DateStackOption",
		"Windows.Storage.Search.CommonFileQuery",
		"Windows.Storage.Search.SortEntry",
		"Windows.Globalization.DayOfWeek",
		"Windows.Globalization.DateTimeFormatting.DateTimeFormatter",
		"Windows.Globalization.DateTimeFormatting.YearFormat",
		"Windows.Globalization.DateTimeFormatting.MonthFormat",
		"Windows.Globalization.DateTimeFormatting.DayFormat",
		"Windows.Globalization.DateTimeFormatting.DayOfWeekFormat",
		"Windows.Globalization.DateTimeFormatting.HourFormat",
		"Windows.Globalization.DateTimeFormatting.MinuteFormat",
		"Windows.Globalization.DateTimeFormatting.SecondFormat",
		"Windows.System.UserProfile.GlobalizationPreferences",
		"Windows.System.UserProfile.UserInformation",
		"Windows.System.UserProfile.AccountPictureKind",
		"Windows.Globalization.CalendarIdentifiers",
		"Windows.Globalization.ClockIdentifiers",
		"Windows.Globalization.Language",
		"Windows.Globalization.ApplicationLanguages",
		"Windows.Globalization.LanguageLayoutDirection",
		"Windows.Globalization.NumberFormatting.INumberFormatter",
		"Windows.Globalization.NumberFormatting.INumberFormatter2",
		"Windows.Globalization.NumberFormatting.INumberParser",
		"Windows.Globalization.NumberFormatting.DecimalFormatter",
		"Windows.UI.Core.CoreCursor",
		"Windows.UI.Core.CoreCursorType",
		"Windows.UI.Core.CorePhysicalKeyStatus",
		"Windows.ApplicationModel.Resources.ResourceLoader",
		"Windows.ApplicationModel.Core.AppRestartFailureReason",
		"Microsoft.Windows.ApplicationModel.Resources.ResourceLoader",
		"Microsoft.Windows.AppLifecycle.AppInstance",
		"Microsoft.Windows.AppLifecycle.AppActivationArguments",
		"Microsoft.Windows.AppLifecycle.ExtendedActivationKind",
		"Microsoft.Windows.AppLifecycle.ActivationRegistrationManager",
		"Microsoft.Windows.AppLifecycle.AppLifecycleContract",
		"Microsoft.Windows.ApplicationModel.DynamicDependency.Bootstrap",
		"Microsoft.Windows.ApplicationModel.DynamicDependency.DynamicDependencyContract",
		"Microsoft.Windows.ApplicationModel.DynamicDependency.PackageDependencyLifetimeArtifactKind",
		"Microsoft.Windows.ApplicationModel.DynamicDependency.PackageDependencyProcessorArchitectures",
		"Microsoft.Windows.ApplicationModel.DynamicDependency.CreatePackageDependencyOptions",
		"Microsoft.Windows.ApplicationModel.DynamicDependency.AddPackageDependencyOptions",
		"Microsoft.Windows.ApplicationModel.DynamicDependency.PackageDependencyRank",
		"Microsoft.Windows.ApplicationModel.DynamicDependency.PackageDependencyContext",
		"Microsoft.Windows.ApplicationModel.DynamicDependency.PackageDependencyContextId",
		"Microsoft.Windows.ApplicationModel.DynamicDependency.PackageVersion",
		"Microsoft.Windows.Security.AccessControl.AccessControlContract",
		"Microsoft.Windows.Security.AccessControl.AppContainerNameAndAccess",
		"Microsoft.Windows.AppNotifications.AppNotificationsContract",
		"Microsoft.Windows.AppNotifications.Builder.AppNotificationBuilderContract",
		"Microsoft.Windows.BadgeNotifications.BadgeNotificationsContract",
		"Microsoft.Windows.ApplicationModel.Resources.MrtCoreContract",
		"Windows.Foundation.Metadata.ApiInformation",
		"Windows.Graphics.Imaging.BitmapDecoder",
		"Windows.Graphics.Imaging.BitmapEncoder",
		"Windows.Graphics.Imaging.BitmapFrame",
		"Windows.Graphics.Imaging.BitmapCodecInformation",
		"Windows.Graphics.Imaging.SoftwareBitmap",
		"Windows.Graphics.Imaging.PixelDataProvider",
		"Windows.Graphics.Imaging.BitmapTransform",
		"Windows.Graphics.Imaging.BitmapBounds",
		"Windows.Graphics.Imaging.BitmapPixelFormat",
		"Windows.Graphics.Imaging.BitmapAlphaMode",
		"Windows.Graphics.Imaging.BitmapFlip",
		"Windows.Graphics.Imaging.BitmapRotation",
		"Windows.Graphics.Imaging.BitmapInterpolationMode",
		"Windows.Graphics.Imaging.ColorManagementMode",
		"Windows.Graphics.Imaging.ExifOrientationMode",
		"Microsoft.Windows.ApplicationModel.Resources.IResourceContext",
		"Microsoft.Windows.ApplicationModel.Resources.IResourceManager",
		"Microsoft.Windows.ApplicationModel.Resources.KnownResourceQualifierName",
		"Microsoft.Windows.ApplicationModel.Resources.ResourceCandidate",
		"Microsoft.Windows.ApplicationModel.Resources.ResourceCandidateKind",
		"Microsoft.Windows.ApplicationModel.Resources.ResourceContext",
		"Microsoft.Windows.ApplicationModel.Resources.ResourceManager",
		"Microsoft.Windows.ApplicationModel.Resources.ResourceMap",
		"Microsoft.Windows.ApplicationModel.Resources.ResourceNotFoundEventArgs",
		"Microsoft.Windows.AppNotifications.AppNotification",
		"Microsoft.Windows.AppNotifications.AppNotificationActivatedEventArgs",
		"Microsoft.Windows.AppNotifications.AppNotificationManager",
		"Microsoft.Windows.AppNotifications.AppNotificationPriority",
		"Microsoft.Windows.AppNotifications.AppNotificationProgressData",
		"Microsoft.Windows.AppNotifications.AppNotificationProgressResult",
		"Microsoft.Windows.AppNotifications.AppNotificationSetting",
		"Microsoft.Windows.AppNotifications.Builder.AppNotificationAudioLooping",
		"Microsoft.Windows.AppNotifications.Builder.AppNotificationBuilder",
		"Microsoft.Windows.AppNotifications.Builder.AppNotificationButton",
		"Microsoft.Windows.AppNotifications.Builder.AppNotificationButtonStyle",
		"Microsoft.Windows.AppNotifications.Builder.AppNotificationComboBox",
		"Microsoft.Windows.AppNotifications.Builder.AppNotificationDuration",
		"Microsoft.Windows.AppNotifications.Builder.AppNotificationImageCrop",
		"Microsoft.Windows.AppNotifications.Builder.AppNotificationProgressBar",
		"Microsoft.Windows.AppNotifications.Builder.AppNotificationScenario",
		"Microsoft.Windows.AppNotifications.Builder.AppNotificationSoundEvent",
		"Microsoft.Windows.AppNotifications.Builder.AppNotificationTextProperties",
		"Microsoft.Windows.BadgeNotifications.BadgeNotificationGlyph",
		"Microsoft.Windows.BadgeNotifications.BadgeNotificationManager",
		"Windows.Graphics.Printing.IPrintDocumentSource",
		"Windows.Graphics.Printing.IPrintTaskOptionsCore",
		"Windows.Graphics.Printing.IPrintTaskOptionsCoreProperties",
		"Windows.Graphics.Printing.IPrintTaskOptionsCoreUIConfiguration",
		"Windows.Graphics.Printing.OptionDetails.IPrintCustomOptionDetails",
		"Windows.Graphics.Printing.OptionDetails.IPrintItemListOptionDetails",
		"Windows.Graphics.Printing.OptionDetails.IPrintOptionDetails",
		"Windows.Graphics.Printing.OptionDetails.IPrintTextOptionDetails",
		"Windows.Graphics.Printing.OptionDetails.PrintCustomItemDetails",
		"Windows.Graphics.Printing.OptionDetails.PrintCustomItemListOptionDetails",
		"Windows.Graphics.Printing.OptionDetails.PrintCustomTextOptionDetails",
		"Windows.Graphics.Printing.OptionDetails.PrintCustomToggleOptionDetails",
		"Windows.Graphics.Printing.OptionDetails.PrintOptionStates",
		"Windows.Graphics.Printing.OptionDetails.PrintOptionType",
		"Windows.Graphics.Printing.OptionDetails.PrintPageRangeOptionDetails",
		"Windows.Graphics.Printing.OptionDetails.PrintTaskOptionChangedEventArgs",
		"Windows.Graphics.Printing.OptionDetails.PrintTaskOptionDetails",
		"Windows.Graphics.Printing.PrintBinding",
		"Windows.Graphics.Printing.PrintBordering",
		"Windows.Graphics.Printing.PrintCollation",
		"Windows.Graphics.Printing.PrintColorMode",
		"Windows.Graphics.Printing.PrintDuplex",
		"Windows.Graphics.Printing.PrintHolePunch",
		"Windows.Graphics.Printing.PrintManager",
		"Windows.Graphics.Printing.PrintManagerInterop",
		"Windows.Graphics.Printing.PrintMediaSize",
		"Windows.Graphics.Printing.PrintMediaType",
		"Windows.Graphics.Printing.PrintOrientation",
		"Windows.Graphics.Printing.PrintPageDescription",
		"Windows.Graphics.Printing.PrintPageInfo",
		"Windows.Graphics.Printing.PrintPageRange",
		"Windows.Graphics.Printing.PrintPageRangeOptions",
		"Windows.Graphics.Printing.PrintQuality",
		"Windows.Graphics.Printing.PrintStaple",
		"Windows.Graphics.Printing.PrintTask",
		"Windows.Graphics.Printing.PrintTaskCompletedEventArgs",
		"Windows.Graphics.Printing.PrintTaskCompletion",
		"Windows.Graphics.Printing.PrintTaskOptions",
		"Windows.Graphics.Printing.PrintTaskProgressingEventArgs",
		"Windows.Graphics.Printing.PrintTaskRequest",
		"Windows.Graphics.Printing.PrintTaskRequestedDeferral",
		"Windows.Graphics.Printing.PrintTaskRequestedEventArgs",
		"Windows.Graphics.Printing.PrintTaskSourceRequestedArgs",
		"Windows.Graphics.Printing.PrintTaskSourceRequestedDeferral",
		"Windows.Graphics.Printing.PrintTaskSourceRequestedHandler",
		"Windows.Graphics.Printing.StandardPrintTaskOptions",
		"Windows.Media.Core.IMediaSource",
		"Windows.Media.Core.MediaSource",
		"Windows.Media.Core.MediaSourceError",
		"Windows.Media.Core.MediaSourceOpenOperationCompletedEventArgs",
		"Windows.Media.Core.MediaSourceState",
		"Windows.Media.Core.MediaSourceStateChangedEventArgs",
		"Windows.Media.Playback.IMediaPlaybackSource",
		"Windows.Media.Playback.MediaPlayer",
		"Windows.Media.Playback.MediaPlayerError",
		"Windows.Media.Playback.MediaPlayerFailedEventArgs",
		"Windows.Media.Playback.MediaPlayerState",
		"Windows.UI.Core.CoreInputDeviceTypes",
		"Windows.UI.Core.CoreVirtualKeyStates",
		"Windows.UI.StartScreen.JumpList",
		"Windows.UI.StartScreen.JumpListItem",
		"Windows.UI.StartScreen.JumpListItemKind",
		"Windows.UI.StartScreen.JumpListSystemGroupKind",
	};

	static readonly Regex _using = new Regex(
		@"^\s*(?:global\s+)?using\s+(?:static\s+)?(?:[A-Za-z_][A-Za-z0-9_]*\s*=\s*)?(?:global::)?(?<name>[A-Za-z_][A-Za-z0-9_.]*)\s*;",
		RegexOptions.Compiled);

	static readonly Regex _qualified = new Regex(
		@"(?<![A-Za-z0-9_.])(?:global::)?(?<name>(?:Microsoft\.)?Windows(?:\.[A-Za-z_][A-Za-z0-9_]*)+)",
		RegexOptions.Compiled);

	public sealed record Finding(string File, int Line, int Column, string Name, string Rule, string Reason);

	/// <summary>The rule that covers <paramref name="name"/>, or null when it is not known to be unsupported.</summary>
	internal static (string Prefix, string Reason)? Match(string name) => Match(name, WinUIProfile);

	internal static (string Prefix, string Reason)? Match(string name, Profile profile)
	{
		(string Prefix, string Reason)? best = null;
		foreach (var rule in profile.Rules)
		{
			var covered = name.Length == rule.Prefix.Length
				? name == rule.Prefix
				: name.StartsWith(rule.Prefix + ".", StringComparison.Ordinal);
			if (covered && (best == null || rule.Prefix.Length > best.Value.Prefix.Length))
				best = rule;
		}
		if (best != null && (profile.IsImplementedNamespace(name) || profile.ImplementedTypes.Any(t => name == t
			|| name.StartsWith(t + ".", StringComparison.Ordinal))))
			return null;
		return best;
	}

	/// <summary>Scans C# source text, reporting each unsupported reference once per line.</summary>
	public static IEnumerable<Finding> ScanSource(string file, string text, Profile? profile = null)
	{
		profile ??= WinUIProfile;
		var lines = text.Split('\n');
		var inBlockComment = false;
		for (var i = 0; i < lines.Length; i++)
		{
			var line = StripComments(lines[i].TrimEnd('\r'), ref inBlockComment);
			var reported = new HashSet<string>();
			var usingMatch = _using.Match(line);
			var candidates = usingMatch.Success
				? new[] { usingMatch.Groups["name"] }
				: _qualified.Matches(line).Select(m => m.Groups["name"]).ToArray();
			foreach (var group in candidates)
			{
				var rule = Match(group.Value, profile);
				if (rule == null || !reported.Add(rule.Value.Prefix))
					continue;
				yield return new Finding(file, i + 1, group.Index + 1, group.Value, rule.Value.Prefix, rule.Value.Reason);
			}
		}
	}

	/// <summary>Scans every .cs file under the project directory, skipping build output and hidden folders.</summary>
	public static IReadOnlyList<Finding> ScanProject(string projectFile, Profile? profile = null)
	{
		var root = Path.GetDirectoryName(Path.GetFullPath(projectFile))!;
		var findings = new List<Finding>();
		foreach (var file in Directory.EnumerateFiles(root, "*.cs", SearchOption.AllDirectories).OrderBy(f => f, StringComparer.Ordinal))
		{
			var relative = Path.GetRelativePath(root, file);
			if (IsBuildOutput(relative))
				continue;
			findings.AddRange(ScanSource(file, File.ReadAllText(file), profile));
		}
		return findings;
	}

	/// <summary>
	/// Prints MSBuild-format diagnostics for <paramref name="projectFile"/> and returns the exit code: 0, or 1 when
	/// <paramref name="severity"/> is "error" and something was found.
	/// </summary>
	public static int Run(string projectFile, string severity, TextWriter output, Profile? profile = null)
	{
		if (string.Equals(severity, "none", StringComparison.OrdinalIgnoreCase))
			return 0;
		profile ??= WinUIProfile;
		var kind = string.Equals(severity, "error", StringComparison.OrdinalIgnoreCase) ? "error" : "warning";
		var findings = ScanProject(projectFile, profile);
		foreach (var f in findings)
			output.WriteLine(
				$"{f.File}({f.Line},{f.Column}): {kind} {profile.Code}: '{f.Name}' is not supported by {profile.Product}: "
				+ $"{f.Reason}. See {profile.DocPath}.");
		return kind == "error" && findings.Count > 0 ? 1 : 0;
	}

	static bool IsBuildOutput(string relativePath) => relativePath
		.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
		.SkipLast(1)
		.Any(s => IsOutputSegment(s)
			|| s.StartsWith(".", StringComparison.Ordinal) || s == "node_modules");

	static bool IsOutputSegment(string s) =>
		s.Equals("bin", StringComparison.OrdinalIgnoreCase) || s.Equals("obj", StringComparison.OrdinalIgnoreCase)
		|| s.StartsWith("bin-", StringComparison.OrdinalIgnoreCase) || s.StartsWith("obj-", StringComparison.OrdinalIgnoreCase);

	static string StripComments(string line, ref bool inBlockComment)
	{
		var result = new System.Text.StringBuilder();
		for (var i = 0; i < line.Length; i++)
		{
			if (inBlockComment)
			{
				if (line[i] == '*' && i + 1 < line.Length && line[i + 1] == '/')
				{
					inBlockComment = false;
					i++;
				}
				continue;
			}
			if (line[i] == '/' && i + 1 < line.Length && line[i + 1] == '/')
				break;
			if (line[i] == '/' && i + 1 < line.Length && line[i + 1] == '*')
			{
				inBlockComment = true;
				i++;
				continue;
			}
			result.Append(line[i]);
		}
		return result.ToString();
	}
}

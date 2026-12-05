using System.Text.RegularExpressions;

namespace Gtk4.Wpf.ProjectConverter;

/// <summary>
/// Finds references to WinRT namespaces that the Gtk4.WinUI layer does not implement, so that the build says so up
/// front instead of failing with a bare "namespace does not exist". The list is documented in
/// <c>docs/winui/unsupported-apis.md</c>; each rule is a namespace or a type, matched as a prefix on name segments.
/// </summary>
static class UnsupportedWinRtScanner
{
	public const string Code = "GTK4WINUI001";

	const string DocPath = "docs/winui/unsupported-apis.md";

	/// <summary>Namespace or type prefix and why it is out of reach. The longest matching prefix wins.</summary>
	internal static readonly (string Prefix, string Reason)[] Rules =
	{
		("Windows.Devices", "device APIs (Bluetooth, geolocation, sensors, USB) have no portable GTK equivalent"),
		("Windows.Media", "media capture, playback and speech APIs are not implemented"),
		("Windows.Networking", "WinRT sockets, connectivity and push notifications are not implemented; use System.Net"),
		("Windows.Security", "WinRT credentials and cryptography are not implemented; use System.Security"),
		("Windows.Web", "WinRT web and HTTP clients are not implemented; use System.Net.Http"),
		("Windows.Data", "WinRT JSON and XML DOM types are not implemented; use System.Text.Json and System.Xml"),
		("Windows.Globalization", "WinRT globalization types other than Language, ApplicationLanguages, the identifiers, DayOfWeek and the number formatters of NumberFormatting are not implemented; use System.Globalization"),
		("Windows.Gaming", "gaming and gamepad APIs are not implemented"),
		("Windows.Services", "Windows services (maps, store) are not implemented"),
		("Windows.Perception", "mixed reality APIs are not implemented"),
		("Windows.Management", "Windows management APIs are not implemented"),
		("Windows.Graphics.Imaging", "WinRT imaging (BitmapDecoder, SoftwareBitmap) is not implemented"),
		("Windows.Graphics.Printing", "printing is not implemented"),
		("Windows.Graphics.Capture", "screen capture is not implemented"),
		("Windows.Graphics.Display", "display information is not implemented"),
		("Windows.Foundation.Metadata", "ApiInformation and the metadata attributes are not implemented"),
		("Windows.Foundation.Diagnostics", "WinRT diagnostics are not implemented"),
		("Windows.ApplicationModel.Background", "background tasks are not implemented"),
		("Windows.ApplicationModel.Contacts", "contacts are not implemented"),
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
		("Windows.Storage.Compression", "storage compression is not implemented; use System.IO.Compression"),
		("Windows.Storage.Provider", "cloud file providers are not implemented"),
		("Windows.Storage.Streams.DataReader", "DataReader is not implemented; use StreamReader over AsStream()"),
		("Windows.Storage.Streams.DataWriter", "DataWriter is not implemented; use StreamWriter over AsStream()"),
		("Windows.Storage.FileProperties.StorageItemThumbnail", "thumbnails are not implemented"),
		("Windows.System.Threading", "ThreadPool and ThreadPoolTimer are not implemented; use System.Threading"),
		("Windows.System.Power", "power state APIs are not implemented"),
		("Windows.System.Profile", "system profile APIs are not implemented"),
		("Windows.System.UserProfile", "user profile APIs are not implemented"),
		("Windows.System.RemoteSystems", "remote systems are not implemented"),
		("Windows.System.Diagnostics", "process diagnostics are not implemented; use System.Diagnostics"),
		("Windows.System.Display", "display requests are not implemented"),
		("Windows.UI.Notifications", "toast and tile notifications are not implemented"),
		("Windows.UI.StartScreen", "jump lists and tiles are not implemented"),
		("Windows.UI.Popups", "MessageDialog is not implemented; use Microsoft.UI.Xaml.Controls.ContentDialog"),
		("Windows.UI.Core", "CoreWindow and CoreDispatcher are not implemented; use DispatcherQueue"),
		("Windows.UI.Composition", "the UWP composition layer is not implemented"),
		("Windows.UI.Input", "UWP input types are not implemented; use Microsoft.UI.Input"),
		("Windows.UI.ViewManagement", "UISettings and ApplicationView are not implemented"),
		("Windows.UI.WebUI", "WebUI is not implemented"),
		("Windows.UI.Xaml", "this is UWP XAML; WinUI 3 uses Microsoft.UI.Xaml"),
		("Microsoft.Windows.AppLifecycle", "AppInstance and activation redirection are not implemented"),
		("Microsoft.Windows.AppNotifications", "app notifications are not implemented"),
		("Microsoft.Windows.PushNotifications", "push notifications are not implemented"),
		("Microsoft.Windows.BadgeNotifications", "badge notifications are not implemented"),
		("Microsoft.Windows.Management.Deployment", "package deployment is not implemented"),
		("Microsoft.Windows.Media.Capture", "media capture is not implemented"),
		("Microsoft.Windows.Security.AccessControl", "access control is not implemented"),
		("Microsoft.Windows.System.Power", "power state APIs are not implemented"),
		("Microsoft.Windows.ApplicationModel.DynamicDependency", "dynamic dependencies are not implemented"),
		("Microsoft.Windows.ApplicationModel.Background", "background tasks are not implemented"),
		("Microsoft.Windows.ApplicationModel.Resources", "the Windows App SDK resource manager is not implemented"),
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
		"Windows.UI.Core",
		"Windows.ApplicationModel.Resources",
		"Windows.ApplicationModel.Core",
		"Microsoft.Windows.ApplicationModel.Resources",
		"Microsoft.Windows.AppLifecycle",
		"Windows.Foundation.Metadata",
		"Windows.Graphics.Imaging",
		"Windows.Storage.Search",
	};

	/// <summary>Types (or namespaces) below a rule's prefix that the layer implements, so they are not reported.</summary>
	internal static readonly string[] ImplementedTypes =
	{
		"Windows.Storage.Search.QueryOptions",
		"Windows.Storage.Search.StorageFileQueryResult",
		"Windows.Storage.Search.IStorageQueryResultBase",
		"Windows.Storage.Search.FolderDepth",
		"Windows.Storage.Search.IndexerOption",
		"Windows.Storage.Search.DateStackOption",
		"Windows.Storage.Search.CommonFileQuery",
		"Windows.Storage.Search.SortEntry",
		"Windows.Globalization.DayOfWeek",
		"Windows.Globalization.CalendarIdentifiers",
		"Windows.Globalization.ClockIdentifiers",
		"Windows.Globalization.Language",
		"Windows.Globalization.ApplicationLanguages",
		"Windows.Globalization.LanguageLayoutDirection",
		"Windows.Globalization.NumberFormatting.INumberFormatter",
		"Windows.Globalization.NumberFormatting.INumberFormatter2",
		"Windows.Globalization.NumberFormatting.INumberParser",
		"Windows.Globalization.NumberFormatting.DecimalFormatter",
		"Windows.UI.Core.CorePhysicalKeyStatus",
		"Windows.ApplicationModel.Resources.ResourceLoader",
		"Windows.ApplicationModel.Core.AppRestartFailureReason",
		"Microsoft.Windows.ApplicationModel.Resources.ResourceLoader",
		"Microsoft.Windows.AppLifecycle.AppInstance",
		"Microsoft.Windows.AppLifecycle.AppActivationArguments",
		"Microsoft.Windows.AppLifecycle.ExtendedActivationKind",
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
	};

	static readonly Regex _using = new Regex(
		@"^\s*(?:global\s+)?using\s+(?:static\s+)?(?:[A-Za-z_][A-Za-z0-9_]*\s*=\s*)?(?:global::)?(?<name>[A-Za-z_][A-Za-z0-9_.]*)\s*;",
		RegexOptions.Compiled);

	static readonly Regex _qualified = new Regex(
		@"(?<![A-Za-z0-9_.])(?:global::)?(?<name>(?:Microsoft\.)?Windows(?:\.[A-Za-z_][A-Za-z0-9_]*)+)",
		RegexOptions.Compiled);

	public sealed record Finding(string File, int Line, int Column, string Name, string Rule, string Reason);

	/// <summary>The rule that covers <paramref name="name"/>, or null when it is not known to be unsupported.</summary>
	internal static (string Prefix, string Reason)? Match(string name)
	{
		(string Prefix, string Reason)? best = null;
		foreach (var rule in Rules)
		{
			var covered = name.Length == rule.Prefix.Length
				? name == rule.Prefix
				: name.StartsWith(rule.Prefix + ".", StringComparison.Ordinal);
			if (covered && (best == null || rule.Prefix.Length > best.Value.Prefix.Length))
				best = rule;
		}
		if (best != null && (Array.IndexOf(PartialNamespaces, name) >= 0 || ImplementedTypes.Any(t => name == t
			|| name.StartsWith(t + ".", StringComparison.Ordinal))))
			return null;
		return best;
	}

	/// <summary>Scans C# source text, reporting each unsupported reference once per line.</summary>
	public static IEnumerable<Finding> ScanSource(string file, string text)
	{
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
				var rule = Match(group.Value);
				if (rule == null || !reported.Add(rule.Value.Prefix))
					continue;
				yield return new Finding(file, i + 1, group.Index + 1, group.Value, rule.Value.Prefix, rule.Value.Reason);
			}
		}
	}

	/// <summary>Scans every .cs file under the project directory, skipping build output and hidden folders.</summary>
	public static IReadOnlyList<Finding> ScanProject(string projectFile)
	{
		var root = Path.GetDirectoryName(Path.GetFullPath(projectFile))!;
		var findings = new List<Finding>();
		foreach (var file in Directory.EnumerateFiles(root, "*.cs", SearchOption.AllDirectories).OrderBy(f => f, StringComparer.Ordinal))
		{
			var relative = Path.GetRelativePath(root, file);
			if (IsBuildOutput(relative))
				continue;
			findings.AddRange(ScanSource(file, File.ReadAllText(file)));
		}
		return findings;
	}

	/// <summary>
	/// Prints MSBuild-format diagnostics for <paramref name="projectFile"/> and returns the exit code: 0, or 1 when
	/// <paramref name="severity"/> is "error" and something was found.
	/// </summary>
	public static int Run(string projectFile, string severity, TextWriter output)
	{
		if (string.Equals(severity, "none", StringComparison.OrdinalIgnoreCase))
			return 0;
		var kind = string.Equals(severity, "error", StringComparison.OrdinalIgnoreCase) ? "error" : "warning";
		var findings = ScanProject(projectFile);
		foreach (var f in findings)
			output.WriteLine(
				$"{f.File}({f.Line},{f.Column}): {kind} {Code}: '{f.Name}' is not supported by Gtk4.WinUI: {f.Reason}. See {DocPath}.");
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

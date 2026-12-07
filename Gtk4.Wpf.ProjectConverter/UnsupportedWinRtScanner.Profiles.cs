using System.Reflection;

namespace Gtk4.Wpf.ProjectConverter;

static partial class UnsupportedWinRtScanner
{
	/// <summary>One layer's view of the scan: its diagnostic code, rules and what it implements.</summary>
	public sealed class Profile
	{
		public Profile(string code, string product, string docPath, (string Prefix, string Reason)[] rules,
			string[] implementedTypes, Func<string, bool> isImplementedNamespace)
		{
			Code = code;
			Product = product;
			DocPath = docPath;
			Rules = rules;
			ImplementedTypes = implementedTypes;
			IsImplementedNamespace = isImplementedNamespace;
		}

		public string Code { get; }

		public string Product { get; }

		public string DocPath { get; }

		public (string Prefix, string Reason)[] Rules { get; }

		/// <summary>Types (or namespaces) below a rule's prefix that the layer implements, so they are not reported.</summary>
		public string[] ImplementedTypes { get; }

		/// <summary>True for a namespace the layer implements in part: a <c>using</c> of it is not reported.</summary>
		public Func<string, bool> IsImplementedNamespace { get; }
	}

	public const string UwpCode = "GTK4UWP001";

	static Profile? _winUIProfile;

	internal static Profile WinUIProfile => _winUIProfile ??= new Profile(Code, "Gtk4.WinUI", DocPath, Rules, ImplementedTypes,
		name => Array.IndexOf(PartialNamespaces, name) >= 0);

	static Profile? _uwpProfile;

	/// <summary>The UWP layer: rules over the WinRT namespaces, with the implemented types read from the generated list.</summary>
	internal static Profile UwpProfile => _uwpProfile ??= BuildUwpProfile();

	/// <summary>The prefixes of <see cref="Rules"/> that do not carry over to UWP (they are implemented there or WinUI-only).</summary>
	static readonly string[] _winUIOnlyPrefixes =
	{
		"Windows.UI.Xaml", "Windows.UI.Core", "Windows.UI.Composition", "Windows.UI.Input", "Windows.UI.Popups",
		"Windows.ApplicationModel.Core", "Microsoft.", "CommunityToolkit.WinUI",
	};

	internal static readonly (string Prefix, string Reason)[] UwpOwnRules =
	{
		("Windows.UI.Core", "only CoreWindow, CoreDispatcher, the event arguments of the window and the key and pointer types exist; the other Windows.UI.Core types (touch hit testing, the preview and animation metrics types) are not implemented"),
		("Windows.UI.Composition", "the part of the composition layer that has no GTK equivalent (effects and the scene graph, interaction trackers) is not implemented"),
		("Windows.UI.Input", "only the pointer, gesture and keyboard types exist; ink, spatial and radial controller input are not implemented"),
		("Windows.UI.Popups", "PopupMenu and the other pop-up types are not implemented (MessageDialog is); use Windows.UI.Xaml.Controls.ContentDialog or MenuFlyout"),
		("Windows.ApplicationModel.Core", "only CoreApplication, its views and events exist; IFrameworkView, CoreApplication.Run, restart and use counts are not implemented"),
		("Windows.UI.Xaml.Controls.Maps", "MapControl and the map types are not implemented"),
		("Windows.UI.Xaml.Core.Direct", "the direct XAML API is not implemented"),
		("Microsoft.UI.Xaml", "WinUI 2 (the Microsoft.UI.Xaml NuGet package) is not part of Gtk4.Uwp in this version; its package reference is removed by the conversion"),
		("Microsoft.Toolkit.Uwp", "the Windows Community Toolkit for UWP binds the real Windows.UI.Xaml; its package is removed by the conversion"),
		("Microsoft.Xaml.Interactivity", "the UWP XAML Behaviors package binds the real Windows.UI.Xaml; its package is removed by the conversion"),
		("Microsoft.Xaml.Interactions", "the UWP XAML Behaviors package binds the real Windows.UI.Xaml; its package is removed by the conversion"),
		("Microsoft.Graphics.Canvas", "Win2D binds Direct2D and the real Windows.UI.Xaml; its package is removed by the conversion"),
		("NotificationsExtensions", "the notifications library of the Windows Community Toolkit needs the Windows notification platform"),
	};

	static Profile BuildUwpProfile()
	{
		var rules = Rules
			.Where(r => !_winUIOnlyPrefixes.Any(p => r.Prefix == p.TrimEnd('.') || r.Prefix.StartsWith(p, StringComparison.Ordinal)))
			.Concat(UwpOwnRules)
			.ToArray();
		var implemented = ReadImplementedTypes();
		var namespaces = new HashSet<string>(StringComparer.Ordinal);
		foreach (var type in implemented)
		{
			var dot = type.LastIndexOf('.');
			if (dot > 0)
				namespaces.Add(type[..dot]);
		}

		// A namespace of Windows.UI.Xaml* is implemented unless a rule above says otherwise.
		return new Profile(UwpCode, "Gtk4.Uwp", "docs/uwp/unsupported-apis.md", rules, implemented,
			name => namespaces.Contains(name));
	}

	static string[] ReadImplementedTypes()
	{
		var assembly = typeof(UnsupportedWinRtScanner).Assembly;
		var resource = assembly.GetManifestResourceNames().First(n => n.EndsWith("UwpImplementedTypes.txt", StringComparison.Ordinal));
		using var reader = new StreamReader(assembly.GetManifestResourceStream(resource)!);
		return reader.ReadToEnd().Split('\n').Select(l => l.Trim())
			.Where(l => l.Length > 0 && l[0] != '#')
			.ToArray();
	}
}

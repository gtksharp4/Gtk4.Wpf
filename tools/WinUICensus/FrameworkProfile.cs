namespace WinUICensus;

/// <summary>What a census run measures: the WinUI 3 surface (default) or the UWP surface.</summary>
public sealed class FrameworkProfile
{
	public static readonly FrameworkProfile WinUI = new()
	{
		Name = "WinUI",
		Title = "WinUI API census",
		FrameworkAssemblies = new HashSet<string>(StringComparer.Ordinal)
		{
			"Microsoft.WinUI",
			"Microsoft.InteractiveExperiences.Projection",
			"Microsoft.Windows.SDK.NET",
			"WinRT.Runtime",
		},
		PresentationNamespaces = new[]
		{
			"Microsoft.UI.Xaml",
			"Microsoft.UI.Xaml.Controls",
			"Microsoft.UI.Xaml.Controls.Primitives",
			"Microsoft.UI.Xaml.Media",
			"Microsoft.UI.Xaml.Media.Imaging",
			"Microsoft.UI.Xaml.Media.Animation",
			"Microsoft.UI.Xaml.Shapes",
			"Microsoft.UI.Xaml.Documents",
			"Microsoft.UI.Xaml.Data",
			"Microsoft.UI.Xaml.Input",
			"Microsoft.UI.Xaml.Navigation",
			"Microsoft.UI.Xaml.Automation",
		},
		ProbeType = "Microsoft.UI.Xaml.Window",
		ReferenceName = "Microsoft.WinUI",
		InScopeNamespacePrefixes = Array.Empty<string>(),
	};

	public static readonly FrameworkProfile Uwp = new()
	{
		Name = "Uwp",
		Title = "UWP API census",
		FrameworkAssemblies = new HashSet<string>(StringComparer.Ordinal)
		{
			"Microsoft.Windows.UI.Xaml",
			"Microsoft.Windows.SDK.NET",
			"WinRT.Runtime",
			"Microsoft.UI.Xaml.Projection",
		},
		PresentationNamespaces = new[]
		{
			"Windows.UI.Xaml",
			"Windows.UI.Xaml.Controls",
			"Windows.UI.Xaml.Controls.Primitives",
			"Windows.UI.Xaml.Media",
			"Windows.UI.Xaml.Media.Imaging",
			"Windows.UI.Xaml.Media.Animation",
			"Windows.UI.Xaml.Media.Media3D",
			"Windows.UI.Xaml.Shapes",
			"Windows.UI.Xaml.Documents",
			"Windows.UI.Xaml.Data",
			"Windows.UI.Xaml.Input",
			"Windows.UI.Xaml.Navigation",
			"Windows.UI.Xaml.Automation",
		},
		ProbeType = "Windows.UI.Xaml.Window",
		ReferenceName = "Windows.UI.Xaml",

		// Namespaces the UWP layer carries: the XAML framework itself, the core window and input types, and (exactly)
		// the namespaces Gtk4.WinUI.Foundation and the Windows.* files of Gtk4.WinUI.Xaml already implement; both are
		// shared with the UWP layer. Update this list when those assemblies gain a namespace.
		InScopeNamespacePrefixes = new[]
		{
			"Windows.UI.Xaml",
			"Windows.UI.Core",
			"Windows.UI.Input",
			"Windows.UI.Composition",
			"Windows.UI.ViewManagement",
		},
		InScopeExactNamespaces = new HashSet<string>(StringComparer.Ordinal)
		{
			"Windows.ApplicationModel.Contacts",
			"Windows.ApplicationModel.Core",
			"Windows.ApplicationModel.DataTransfer",
			"Windows.ApplicationModel.DataTransfer.DragDrop",
			"Windows.ApplicationModel.Resources",
			"Windows.Devices.Geolocation",
			"Windows.Devices.Input",
			"Windows.Foundation.Metadata",
			"Windows.Globalization",
			"Windows.Globalization.NumberFormatting",
			"Windows.Graphics.Effects",
			"Windows.Graphics.Imaging",
			"Windows.Graphics.Printing",
			"Windows.Graphics.Printing.OptionDetails",
			"Windows.Media.Core",
			"Windows.Media.Playback",
			"Windows.Storage",
			"Windows.Storage.FileProperties",
			"Windows.Storage.Pickers",
			"Windows.Storage.Provider",
			"Windows.Storage.Search",
			"Windows.Storage.Streams",
			"Windows.System",
			"Windows.System.Threading",
			"Windows.UI.Popups",
			"Windows.UI.StartScreen",
		},
	};

	public string Name { get; init; } = "";

	public string Title { get; init; } = "";

	public IReadOnlySet<string> FrameworkAssemblies { get; init; } = new HashSet<string>();

	public string[] PresentationNamespaces { get; init; } = Array.Empty<string>();

	/// <summary>A type that must resolve in the metadata for it to be the right reference set.</summary>
	public string ProbeType { get; init; } = "";

	/// <summary>The XAML framework name used in report headings.</summary>
	public string ReferenceName { get; init; } = "";

	/// <summary>Extra Windows.* namespace prefixes (with their children) counted as in scope.</summary>
	public string[] InScopeNamespacePrefixes { get; init; } = Array.Empty<string>();

	/// <summary>Windows.* namespaces (exact, without children) the shared foundation layer already implements.</summary>
	public IReadOnlySet<string> InScopeExactNamespaces { get; init; } = new HashSet<string>();

	public bool IsUwp => Name == "Uwp";

	public static FrameworkProfile Parse(string value) => value.ToLowerInvariant() switch
	{
		"winui" => WinUI,
		"uwp" => Uwp,
		_ => throw new ArgumentException("Unknown framework " + value + " (WinUI or Uwp)"),
	};

	public bool IsFrameworkAssembly(string? name) =>
		name != null && (FrameworkAssemblies.Contains(name)
			|| (!IsUwp && name.StartsWith("Microsoft.Windows.", StringComparison.Ordinal)
				&& name.EndsWith(".Projection", StringComparison.Ordinal)));

	public bool IsInScopeNamespace(string ns) =>
		InScopeExactNamespaces.Contains(ns)
		|| InScopeNamespacePrefixes.Any(p => ns == p || ns.StartsWith(p + ".", StringComparison.Ordinal));
}

using System.Collections.Generic;

namespace Microsoft.Windows.ApplicationModel.Resources;

public interface IResourceContext
{
	IDictionary<string, string> QualifierValues { get; }
}

/// <summary>
/// The qualifiers a lookup runs under. The layer keeps them for the app to read and write, but resolves strings
/// by name only: the language comes from the UI culture and <c>ApplicationLanguages.PrimaryLanguageOverride</c>.
/// </summary>
public sealed class ResourceContext : IResourceContext
{
	internal ResourceContext()
	{
	}

	public IDictionary<string, string> QualifierValues { get; } =
		new Dictionary<string, string>(global::System.StringComparer.OrdinalIgnoreCase);
}

public sealed class KnownResourceQualifierName
{
	KnownResourceQualifierName()
	{
	}

	public static string Contrast => "Contrast";

	public static string Custom => "Custom";

	public static string DeviceFamily => "DeviceFamily";

	public static string HomeRegion => "HomeRegion";

	public static string Language => "Language";

	public static string LayoutDirection => "LayoutDirection";

	public static string Scale => "Scale";

	public static string TargetSize => "TargetSize";

	public static string Theme => "Theme";
}

using System.Collections.Generic;

namespace Microsoft.Windows.Globalization;

/// <summary>
/// The Windows App SDK view of the app languages. It shares its state with
/// <see cref="global::Windows.Globalization.ApplicationLanguages"/>, so an override set through either class is
/// seen through both and by <c>ResourceLoader</c>.
/// </summary>
public static class ApplicationLanguages
{
	public static IReadOnlyList<string> Languages => global::Windows.Globalization.ApplicationLanguages.Languages;

	public static IReadOnlyList<string> ManifestLanguages =>
		global::Windows.Globalization.ApplicationLanguages.ManifestLanguages;

	public static string PrimaryLanguageOverride
	{
		get => global::Windows.Globalization.ApplicationLanguages.PrimaryLanguageOverride;
		set => global::Windows.Globalization.ApplicationLanguages.PrimaryLanguageOverride = value;
	}
}

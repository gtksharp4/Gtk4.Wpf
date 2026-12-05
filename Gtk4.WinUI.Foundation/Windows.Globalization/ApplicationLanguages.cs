using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Windows.Globalization;

/// <summary>
/// The languages of the app: the user interface language of the current culture followed by its parent cultures.
/// There is no package manifest, so <see cref="ManifestLanguages"/> is the same list.
/// </summary>
public static class ApplicationLanguages
{
	static string _override = string.Empty;

	public static IReadOnlyList<string> Languages
	{
		get
		{
			var tags = new List<string>();
			if (_override.Length > 0)
				tags.Add(_override);
			for (var culture = CultureInfo.CurrentUICulture; culture.Name.Length > 0; culture = culture.Parent)
				if (!tags.Contains(culture.Name))
					tags.Add(culture.Name);
			return tags.Count > 0 ? tags : new List<string> { "en-US" };
		}
	}

	public static IReadOnlyList<string> ManifestLanguages => Languages.ToList();

	/// <summary>A language tag put first in <see cref="Languages"/>; empty clears it.</summary>
	public static string PrimaryLanguageOverride
	{
		get => _override;
		set
		{
			value ??= string.Empty;
			if (value.Length > 0 && !Language.IsWellFormed(value))
				throw new global::System.ArgumentException("The language tag is not well formed.", nameof(value));
			_override = value;
		}
	}
}

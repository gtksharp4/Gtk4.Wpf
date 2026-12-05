using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace Windows.Globalization;

public enum LanguageLayoutDirection
{
	Ltr = 0,
	Rtl = 1,
	TtbLtr = 2,
	TtbRtl = 3,
}

/// <summary>
/// A language by BCP-47 tag, described from the .NET culture data. <see cref="Script"/> is the tag's script
/// subtag when it has one, otherwise the usual script of the language.
/// </summary>
public sealed class Language
{
	static readonly Regex _wellFormed = new Regex(
		@"^[A-Za-z]{2,3}(-[A-Za-z]{4})?(-([A-Za-z]{2}|[0-9]{3}))?(-([A-Za-z0-9]{5,8}|[0-9][A-Za-z0-9]{3}))*"
		+ @"(-[A-WY-Za-wy-z0-9](-[A-Za-z0-9]{2,8})+)*(-[xX](-[A-Za-z0-9]{1,8})+)?$",
		RegexOptions.CultureInvariant);

	readonly CultureInfo _culture;

	public Language(string languageTag)
	{
		if (languageTag == null)
			throw new ArgumentNullException(nameof(languageTag));
		if (!IsWellFormed(languageTag))
			throw new ArgumentException("The language tag is not well formed.", nameof(languageTag));
		LanguageTag = languageTag;
		try
		{
			_culture = CultureInfo.GetCultureInfo(languageTag);
		}
		catch (CultureNotFoundException)
		{
			_culture = CultureInfo.InvariantCulture;
		}
	}

	public static string CurrentInputMethodLanguageTag => CultureInfo.CurrentCulture.Name;

	public string LanguageTag { get; }

	public string DisplayName => _culture.DisplayName;

	public string NativeName => _culture.NativeName;

	/// <summary>The Windows three-letter language name, for example ENU.</summary>
	public string AbbreviatedName => _culture.ThreeLetterWindowsLanguageName;

	public LanguageLayoutDirection LayoutDirection =>
		_culture.TextInfo.IsRightToLeft ? LanguageLayoutDirection.Rtl : LanguageLayoutDirection.Ltr;

	public string Script
	{
		get
		{
			var parts = LanguageTag.Split('-');
			var script = parts.Skip(1).FirstOrDefault(p => p.Length == 4 && p.All(char.IsLetter));
			if (script != null)
				return char.ToUpperInvariant(script[0]) + script.Substring(1).ToLowerInvariant();
			string language = parts[0].ToLowerInvariant();
			string region = parts.Skip(1).FirstOrDefault(p => p.Length == 2)?.ToUpperInvariant() ?? string.Empty;
			switch (language)
			{
				case "ja": return "Jpan";
				case "ko": return "Kore";
				case "zh": return region == "TW" || region == "HK" || region == "MO" ? "Hant" : "Hans";
				case "ar": case "fa": case "ur": case "ps": case "ug": return "Arab";
				case "he": case "yi": return "Hebr";
				case "ru": case "uk": case "bg": case "be": case "mk": case "kk": case "mn": return "Cyrl";
				case "el": return "Grek";
				case "th": return "Thai";
				case "hi": case "mr": case "ne": return "Deva";
				case "bn": return "Beng";
				case "ta": return "Taml";
				default: return "Latn";
			}
		}
	}

	public static bool IsWellFormed(string languageTag) => languageTag != null && _wellFormed.IsMatch(languageTag);

	/// <summary>Always false: the layer has no input method languages to switch.</summary>
	public static bool TrySetInputMethodLanguageTag(string languageTag) => false;

	/// <summary>The subtags after the extension <paramref name="singleton"/>, up to the next singleton.</summary>
	public IReadOnlyList<string> GetExtensionSubtags(string singleton)
	{
		if (singleton == null || singleton.Length != 1)
			throw new ArgumentException("The singleton must be one character.", nameof(singleton));
		var result = new List<string>();
		bool inside = false;
		foreach (var part in LanguageTag.Split('-').Skip(1))
		{
			if (part.Length == 1)
				inside = string.Equals(part, singleton, StringComparison.OrdinalIgnoreCase);
			else if (inside)
				result.Add(part);
		}
		return result;
	}
}

using System;

namespace Microsoft.UI.Xaml.Media;

/// <summary>A font family name, or a comma-separated list of fallbacks.</summary>
public class FontFamily
{
	public FontFamily(string familyName)
	{
		Source = familyName ?? throw new ArgumentNullException(nameof(familyName));
	}

	/// <summary>The default UI font: Segoe UI Variable on Windows, the platform sans-serif elsewhere.</summary>
	public static FontFamily XamlAutoFontFamily { get; } = new FontFamily("Segoe UI Variable, Segoe UI, sans-serif");

	public string Source { get; }

	public override string ToString() => Source;

	public override bool Equals(object? obj) =>
		obj is FontFamily other && string.Equals(Source, other.Source, StringComparison.OrdinalIgnoreCase);

	public override int GetHashCode() => StringComparer.OrdinalIgnoreCase.GetHashCode(Source);

	internal global::System.Windows.Media.FontFamily ToWpf() => new global::System.Windows.Media.FontFamily(Source);
}

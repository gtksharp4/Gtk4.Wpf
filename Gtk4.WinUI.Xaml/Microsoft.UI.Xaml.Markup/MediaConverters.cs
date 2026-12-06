using System.Globalization;
using Microsoft.UI.Xaml.Media;

namespace Microsoft.UI.Xaml.Markup;

/// <summary>String conversions of the media value types that XAML writes in attributes.</summary>
static class MediaConverters
{
	/// <summary>A <see cref="Matrix"/> is "m11,m12,m21,m22,offsetX,offsetY" or "Identity".</summary>
	public static bool TryParse(global::System.Type type, string text, out object? value)
	{
		value = null;
		if (type != typeof(Matrix))
			return false;
		if (text.Trim() == "Identity")
		{
			value = Matrix.Identity;
			return true;
		}
		var parts = text.Split(new[] { ',', ' ' }, global::System.StringSplitOptions.RemoveEmptyEntries);
		if (parts.Length != 6)
			throw new XamlParseException($"Cannot convert '{text}' to Matrix: six numbers are needed.");
		var n = new double[6];
		for (int i = 0; i < 6; i++)
			n[i] = double.Parse(parts[i], NumberStyles.Float, CultureInfo.InvariantCulture);
		value = new Matrix(n[0], n[1], n[2], n[3], n[4], n[5]);
		return true;
	}
}

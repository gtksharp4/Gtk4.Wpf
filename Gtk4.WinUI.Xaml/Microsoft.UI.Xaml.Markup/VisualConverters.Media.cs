using System;
using Microsoft.UI.Xaml.Media.Media3D;
using Windows.Foundation;

namespace Microsoft.UI.Xaml.Markup;

static partial class VisualConverters
{
	/// <summary>The string forms of Size ("w,h") and Matrix3D (the sixteen elements, row by row).</summary>
	static bool TryParseMedia(Type type, string text, out object? value)
	{
		value = null;
		if (type == typeof(Size))
		{
			var n = Numbers(text);
			if (n.Length != 2) throw new XamlParseException($"Cannot convert '{text}' to Size.");
			value = new Size(n[0], n[1]);
		}
		else if (type == typeof(Matrix3D))
		{
			var n = Numbers(text);
			if (n.Length != 16) throw new XamlParseException($"Cannot convert '{text}' to Matrix3D: sixteen numbers are needed.");
			value = new Matrix3D(n[0], n[1], n[2], n[3], n[4], n[5], n[6], n[7], n[8], n[9], n[10], n[11], n[12], n[13], n[14],
				n[15]);
		}
		else return false;
		return true;
	}
}

using System.Collections.Generic;
using Microsoft.UI.Xaml.Media;
using Windows.UI;

namespace Microsoft.UI.Xaml;

/// <summary>
/// A resource dictionary of the system palette colors (<c>SystemAccentColor</c>, <c>SystemBaseHighColor</c>, ...) that
/// an app overrides for a part of the tree. Setting a property stores the color under its resource key and also stores
/// a brush for each built-in Fluent brush the layer makes from that color (for example
/// <c>SystemControlForegroundBaseHighBrush</c>
/// from <c>SystemBaseHighColor</c>), so that a control under the dictionary resolves the new color. A property set to
/// null removes the color and those brushes. As in WinUI, only the brushes made from these colors change: the Fluent
/// control brushes (<c>ControlFillColorDefaultBrush</c> and the like) are not derived from the palette.
/// </summary>
public partial class ColorPaletteResources : ResourceDictionary
{
	public ColorPaletteResources()
	{
	}

	Color? Read(string name) =>
		TryGetValue("System" + name + "Color", out var value) && value is Color color ? color : (Color?)null;

	void Write(string name, Color? color)
	{
		string key = "System" + name + "Color";
		foreach (var (brush, opacity) in FluentResources.BrushesFromColor(key, _light))
		{
			if (color is Color c)
			{
				var made = new SolidColorBrush(c);
				if (opacity != 1) made.Opacity = opacity;
				this[brush] = made;
			}
			else
				Remove(brush);
		}
		if (color is Color value)
			this[key] = value;
		else
			Remove(key);
	}

	public Color? Accent
	{
		get => Read("Accent");
		set => Write("Accent", value);
	}

	public Color? AltHigh
	{
		get => Read("AltHigh");
		set => Write("AltHigh", value);
	}

	public Color? AltLow
	{
		get => Read("AltLow");
		set => Write("AltLow", value);
	}

	public Color? AltMedium
	{
		get => Read("AltMedium");
		set => Write("AltMedium", value);
	}

	public Color? AltMediumHigh
	{
		get => Read("AltMediumHigh");
		set => Write("AltMediumHigh", value);
	}

	public Color? AltMediumLow
	{
		get => Read("AltMediumLow");
		set => Write("AltMediumLow", value);
	}

	public Color? BaseHigh
	{
		get => Read("BaseHigh");
		set => Write("BaseHigh", value);
	}

	public Color? BaseLow
	{
		get => Read("BaseLow");
		set => Write("BaseLow", value);
	}

	public Color? BaseMedium
	{
		get => Read("BaseMedium");
		set => Write("BaseMedium", value);
	}

	public Color? BaseMediumHigh
	{
		get => Read("BaseMediumHigh");
		set => Write("BaseMediumHigh", value);
	}

	public Color? BaseMediumLow
	{
		get => Read("BaseMediumLow");
		set => Write("BaseMediumLow", value);
	}

	public Color? ChromeAltLow
	{
		get => Read("ChromeAltLow");
		set => Write("ChromeAltLow", value);
	}

	public Color? ChromeBlackHigh
	{
		get => Read("ChromeBlackHigh");
		set => Write("ChromeBlackHigh", value);
	}

	public Color? ChromeBlackLow
	{
		get => Read("ChromeBlackLow");
		set => Write("ChromeBlackLow", value);
	}

	public Color? ChromeBlackMedium
	{
		get => Read("ChromeBlackMedium");
		set => Write("ChromeBlackMedium", value);
	}

	public Color? ChromeBlackMediumLow
	{
		get => Read("ChromeBlackMediumLow");
		set => Write("ChromeBlackMediumLow", value);
	}

	public Color? ChromeDisabledHigh
	{
		get => Read("ChromeDisabledHigh");
		set => Write("ChromeDisabledHigh", value);
	}

	public Color? ChromeDisabledLow
	{
		get => Read("ChromeDisabledLow");
		set => Write("ChromeDisabledLow", value);
	}

	public Color? ChromeGray
	{
		get => Read("ChromeGray");
		set => Write("ChromeGray", value);
	}

	public Color? ChromeHigh
	{
		get => Read("ChromeHigh");
		set => Write("ChromeHigh", value);
	}

	public Color? ChromeLow
	{
		get => Read("ChromeLow");
		set => Write("ChromeLow", value);
	}

	public Color? ChromeMedium
	{
		get => Read("ChromeMedium");
		set => Write("ChromeMedium", value);
	}

	public Color? ChromeMediumLow
	{
		get => Read("ChromeMediumLow");
		set => Write("ChromeMediumLow", value);
	}

	public Color? ChromeWhite
	{
		get => Read("ChromeWhite");
		set => Write("ChromeWhite", value);
	}

	public Color? ErrorText
	{
		get => Read("ErrorText");
		set => Write("ErrorText", value);
	}

	public Color? ListLow
	{
		get => Read("ListLow");
		set => Write("ListLow", value);
	}

	public Color? ListMedium
	{
		get => Read("ListMedium");
		set => Write("ListMedium", value);
	}
}

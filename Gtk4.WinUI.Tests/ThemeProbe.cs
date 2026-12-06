using System.Numerics;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Hosting;

namespace Gtk4.WinUI.Tests;

/// <summary>Reads what the theme animations and transitions apply to an element, apart from its own Translation and Scale.</summary>
static class ThemeProbe
{
	public static Vector3 Translation(UIElement element)
	{
		var t = ElementCompositionPreview.ElementVisualOf(element).ThemeTranslate;
		return new Vector3(t.X, t.Y, 0);
	}

	public static Vector3 Scale(UIElement element)
	{
		var s = ElementCompositionPreview.ElementVisualOf(element).ThemeScale;
		return new Vector3(s.X, s.Y, 1);
	}

	public static ElementVisual Visual(UIElement element) => ElementCompositionPreview.ElementVisualOf(element);
}

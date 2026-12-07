using Microsoft.UI.Xaml.Media;

namespace Microsoft.UI.Xaml.Controls;

public partial class IconSource : DependencyObject
{
	internal IconSource()
	{
	}

	public static DependencyProperty ForegroundProperty { get; } = DependencyProperty.Register(
		nameof(Foreground), typeof(Brush), typeof(IconSource), new PropertyMetadata(null!));

	public Brush Foreground
	{
		get => (Brush)GetValue(ForegroundProperty);
		set => SetValue(ForegroundProperty, value);
	}
}

public class ImageIconSource : IconSource
{
	public ImageIconSource()
	{
	}

	public static DependencyProperty ImageSourceProperty { get; } = DependencyProperty.Register(
		nameof(ImageSource), typeof(ImageSource), typeof(ImageIconSource), new PropertyMetadata(null!));

	public ImageSource ImageSource
	{
		get => (ImageSource)GetValue(ImageSourceProperty);
		set => SetValue(ImageSourceProperty, value);
	}
}

/// <summary>The Fluent theme colours, brushes and fonts as theme dictionaries; the layer's controls carry their own styling.</summary>
public sealed partial class XamlControlsResources : ResourceDictionary
{
	public XamlControlsResources()
	{
		FluentResources.Populate(this);
	}

	public static DependencyProperty UseCompactResourcesProperty { get; } = DependencyProperty.Register(
		nameof(UseCompactResources), typeof(bool), typeof(XamlControlsResources), new PropertyMetadata(false));

	/// <summary>
	/// Stored and bindable like WinUI's: the layer's built-in Fluent resources have one density, so a value does
	/// not switch to compact sizes.
	/// </summary>
	public bool UseCompactResources
	{
		get => (bool)GetValue(UseCompactResourcesProperty);
		set => SetValue(UseCompactResourcesProperty, value);
	}

	/// <summary>
	/// Does nothing beyond checking its argument: reveal lights belong to the removed Reveal focus style, and the
	/// layer's controls have no hover light to attach.
	/// </summary>
	public static void EnsureRevealLights(UIElement element)
	{
		if (element == null) throw new global::System.ArgumentNullException(nameof(element));
	}
}

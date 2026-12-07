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
		nameof(UseCompactResources), typeof(bool), typeof(XamlControlsResources),
		new PropertyMetadata(false, (d, e) => ((XamlControlsResources)d).RefreshVariant()));

	/// <summary>
	/// Switches the dictionary to compact sizes: the vertical padding of the button family and the CheckBox height
	/// shrink (<see cref="CompactOverrides"/>, the layer's own values, not the WinUI 2 compact resources). Only the
	/// controls the layer styles read these resources, and a control resolves them when its style is applied, so merge the
	/// dictionary before the content that uses it is created.
	/// </summary>
	public bool UseCompactResources
	{
		get => (bool)GetValue(UseCompactResourcesProperty);
		set => SetValue(UseCompactResourcesProperty, value);
	}

	internal static readonly (string Key, object Value)[] CompactOverrides =
	{
		("ButtonPadding", new Thickness(11, 3, 11, 4)),
		("HyperlinkButtonPadding", new Thickness(0, 3, 0, 4)),
		("CheckBoxHeight", 24.0),
	};

	internal static readonly (string Key, object Value)[] SquareOverrides =
	{
		("ControlCornerRadius", new CornerRadius(0)),
		("OverlayCornerRadius", new CornerRadius(0)),
	};

	bool _squareCorners;

	/// <summary>The square-cornered variant the older WinUI 2 style versions select.</summary>
	internal bool UseSquareCorners
	{
		get => _squareCorners;
		set
		{
			if (_squareCorners == value)
				return;
			_squareCorners = value;
			RefreshVariant();
		}
	}

	void RefreshVariant()
	{
		ApplyOverrides(CompactOverrides, UseCompactResources);
		ApplyOverrides(SquareOverrides, _squareCorners);
	}

	void ApplyOverrides((string Key, object Value)[] overrides, bool on)
	{
		foreach (var (key, value) in overrides)
		{
			if (on)
				this[key] = value;
			else
				Remove(key);
		}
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

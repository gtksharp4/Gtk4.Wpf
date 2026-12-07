using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// The light-dismiss layer of an overlay pane: a layer over the content that closes the pane when pressed, and shows
/// the smoke fill when <see cref="LightDismissOverlayMode"/> is On (Auto draws none: it means On on Xbox only).
/// </summary>
public partial class SplitView
{
	readonly Border _dismissLayer = new Border { Visibility = Visibility.Collapsed };

	internal UIElement DismissLayer => _dismissLayer;

	public static DependencyProperty LightDismissOverlayModeProperty { get; } = DependencyProperty.Register(
		nameof(LightDismissOverlayMode), typeof(LightDismissOverlayMode), typeof(SplitView),
		new PropertyMetadata(LightDismissOverlayMode.Auto));

	public LightDismissOverlayMode LightDismissOverlayMode
	{
		get => (LightDismissOverlayMode)GetValue(LightDismissOverlayModeProperty);
		set => SetValue(LightDismissOverlayModeProperty, value);
	}

	void AddDismissLayer()
	{
		Grid.SetColumnSpan(_dismissLayer, 2);
		_dismissLayer.PointerPressed += OnDismissLayerPressed;
		_grid.Children.Add(_dismissLayer);
	}

	void OnDismissLayerPressed(object sender, PointerRoutedEventArgs e)
	{
		if (!IsPaneOverlay)
			return;
		e.Handled = true;
		IsPaneOpen = false;
	}

	void UpdateDismissLayer()
	{
		bool shown = IsPaneOverlay;
		_dismissLayer.Visibility = shown ? Visibility.Visible : Visibility.Collapsed;
		_dismissLayer.Background = LightDismissOverlayMode == LightDismissOverlayMode.On
			? FluentBrush.Get(this, "SmokeFillColorDefaultBrush") : FluentBrush.Transparent;
	}

	void ApplyDismissMode(DependencyProperty dp)
	{
		if (dp == LightDismissOverlayModeProperty)
			UpdateDismissLayer();
	}
}

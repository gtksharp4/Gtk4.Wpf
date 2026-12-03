using Wpf = System.Windows;

namespace Microsoft.UI.Xaml;

public partial class FrameworkElement
{
	public static DependencyProperty AllowFocusOnInteractionProperty { get; } = DependencyProperty.Register(
		nameof(AllowFocusOnInteraction), typeof(bool), typeof(FrameworkElement), new PropertyMetadata(true));

	public static DependencyProperty AllowFocusWhenDisabledProperty { get; } = DependencyProperty.Register(
		nameof(AllowFocusWhenDisabled), typeof(bool), typeof(FrameworkElement), new PropertyMetadata(false));

	/// <summary>
	/// False keeps a pointer press from moving the focus to this element (the GTK widget's focus-on-click); the
	/// keyboard and <see cref="UIElement.Focus"/> still can.
	/// </summary>
	public bool AllowFocusOnInteraction
	{
		get => (bool)GetValue(AllowFocusOnInteractionProperty);
		set => SetValue(AllowFocusOnInteractionProperty, value);
	}

	/// <summary>Stored: GTK never focuses a disabled widget, so a disabled element stays unfocusable.</summary>
	public bool AllowFocusWhenDisabled
	{
		get => (bool)GetValue(AllowFocusWhenDisabledProperty);
		set => SetValue(AllowFocusWhenDisabledProperty, value);
	}

	void ApplyAllowFocusOnInteraction(bool allow)
	{
		if (Peer.IsWidgetCreated)
		{
			Peer.Widget.FocusOnClick = allow;
			return;
		}
		// The widget does not exist yet: apply the value once it does.
		Wpf.RoutedEventHandler? onLoaded = null;
		onLoaded = (s, e) =>
		{
			Peer.Loaded -= onLoaded;
			if (Peer.IsWidgetCreated)
				Peer.Widget.FocusOnClick = AllowFocusOnInteraction;
		};
		Peer.Loaded += onLoaded;
	}
}

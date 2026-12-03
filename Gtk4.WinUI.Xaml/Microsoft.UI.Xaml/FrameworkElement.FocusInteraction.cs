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
		if (Peer.HasBackingWidget || Peer.IsWidgetCreated)
		{
			SetFocusOnClick(Peer.Widget, Peer.FocusWidget, allow);
			return;
		}
		// The widget does not exist yet: apply the value once it does.
		Wpf.RoutedEventHandler? onLoaded = null;
		onLoaded = (s, e) =>
		{
			Peer.Loaded -= onLoaded;
			if (Peer.HasBackingWidget || Peer.IsWidgetCreated)
				SetFocusOnClick(Peer.Widget, Peer.FocusWidget, AllowFocusOnInteraction);
		};
		Peer.Loaded += onLoaded;
	}

	// A composite widget (Gtk.Entry) takes the click in its delegate Gtk.Text, which has its own focus-on-click flag.
	static void SetFocusOnClick(Gtk.Widget widget, Gtk.Widget focus, bool allow)
	{
		widget.FocusOnClick = allow;
		focus.FocusOnClick = allow;
		if (focus is Gtk.IEditable editable && editable.Delegate is Gtk.Widget inner)
			inner.FocusOnClick = allow;
	}
}

using System.Windows.Media;

namespace System.Windows.Controls;

public partial class Image
{
	/// <summary>
	/// Identifies the <see cref="DpiChanged"/> routed event (shared with <see cref="Window.DpiChangedEvent"/>).
	/// </summary>
	public static readonly RoutedEvent DpiChangedEvent = Window.DpiChangedEvent.AddOwner(typeof(Image));

	bool _hasDpiChangedEverFired;

	/// <summary>Creates an image.</summary>
	public Image() => Loaded += (_, _) => RaiseInitialDpiChanged();

	/// <summary>
	/// Occurs the first time the image is measured (so the app can load the best bitmap for the initial DPI) and
	/// whenever the DPI it is rendered at changes.
	/// </summary>
	public event DpiChangedEventHandler DpiChanged
	{
		add => AddHandler(DpiChangedEvent, value);
		remove => RemoveHandler(DpiChangedEvent, value);
	}

	/// <summary>Raises <see cref="DpiChanged"/>.</summary>
	protected override void OnDpiChanged(DpiScale oldDpi, DpiScale newDpi)
	{
		_hasDpiChangedEverFired = true;
		RaiseEvent(new DpiChangedEventArgs(oldDpi, newDpi, DpiChangedEvent, this));
	}

	// WPF Image.MeasureOverride: the first measure raises DpiChanged (old == new) unless a DPI change already did.
	// GTK drives layout, so Loaded (the first time the image is shown) counts as well.
	void RaiseInitialDpiChanged()
	{
		if (_hasDpiChangedEverFired) return;
		_hasDpiChangedEverFired = true;
		var dpi = VisualTreeHelper.GetDpi(this);
		OnDpiChanged(dpi, dpi);
	}
}

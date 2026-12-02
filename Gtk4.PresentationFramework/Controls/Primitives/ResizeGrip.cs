namespace System.Windows.Controls.Primitives;

/// <summary>
/// The resize grip of a window's bottom-right corner. Stored only: it draws nothing and takes no input, so a
/// template that places it (the Fluent NavigationWindow and Window styles) builds.
/// </summary>
public class ResizeGrip : Control
{
	static ResizeGrip() =>
		DefaultStyleKeyProperty.OverrideMetadata(typeof(ResizeGrip), new PropertyMetadata(typeof(ResizeGrip)));

	/// <inheritdoc/>
	protected override Gtk.Widget CreateWidget() => new Gtk.Box(Gtk.Orientation.Vertical, 0);
}

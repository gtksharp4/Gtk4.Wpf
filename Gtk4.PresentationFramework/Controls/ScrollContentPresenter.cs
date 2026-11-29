using System.Windows.Controls.Primitives;

namespace System.Windows.Controls;

/// <summary>
/// The scrolling region of a templated <see cref="ScrollViewer"/> (<c>PART_ScrollContentPresenter</c>). GTK gap:
/// the ScrollViewer always renders natively in a <see cref="Gtk.ScrolledWindow"/>, so this presenter never creates
/// a widget or takes the content; it exposes the owner's native adjustments as <see cref="IScrollInfo"/>.
/// </summary>
public sealed class ScrollContentPresenter : ContentPresenter, IScrollInfo
{
	/// <summary>Identifies <see cref="CanContentScroll"/>; shared with <see cref="ScrollViewer"/>.</summary>
	public static readonly DependencyProperty CanContentScrollProperty =
		ScrollViewer.CanContentScrollProperty.AddOwner(typeof(ScrollContentPresenter));

	/// <summary>Creates a presenter.</summary>
	public ScrollContentPresenter() { }

	/// <summary>Whether the content scrolls itself (logical scrolling).</summary>
	public bool CanContentScroll
	{
		get => (bool)GetValue(CanContentScrollProperty)!;
		set => SetValue(CanContentScrollProperty, value);
	}

	/// <inheritdoc/>
	protected override Gtk.Widget CreateWidget() => _widget = new Gtk.Box(Gtk.Orientation.Vertical, 0);

	Gtk.Box? _widget;

	/// <inheritdoc/>
	internal override bool IsWidgetCreated => _widget != null;

	/// <inheritdoc/>
	public bool CanVerticallyScroll { get; set; }

	/// <inheritdoc/>
	public bool CanHorizontallyScroll { get; set; }

	ScrollViewer? _owner;

	/// <inheritdoc/>
	public ScrollViewer? ScrollOwner
	{
		get => _owner;
		set => _owner = value;
	}

	/// <inheritdoc/>
	public double ExtentWidth => _owner?.ExtentWidth ?? 0;

	/// <inheritdoc/>
	public double ExtentHeight => _owner?.ExtentHeight ?? 0;

	/// <inheritdoc/>
	public double ViewportWidth => _owner?.ViewportWidth ?? 0;

	/// <inheritdoc/>
	public double ViewportHeight => _owner?.ViewportHeight ?? 0;

	/// <inheritdoc/>
	public double HorizontalOffset => _owner?.HorizontalOffset ?? 0;

	/// <inheritdoc/>
	public double VerticalOffset => _owner?.VerticalOffset ?? 0;

	/// <inheritdoc/>
	public void LineUp() => _owner?.LineUp();

	/// <inheritdoc/>
	public void LineDown() => _owner?.LineDown();

	/// <inheritdoc/>
	public void LineLeft() => _owner?.LineLeft();

	/// <inheritdoc/>
	public void LineRight() => _owner?.LineRight();

	/// <inheritdoc/>
	public void PageUp() => _owner?.PageUp();

	/// <inheritdoc/>
	public void PageDown() => _owner?.PageDown();

	/// <inheritdoc/>
	public void PageLeft() => _owner?.PageLeft();

	/// <inheritdoc/>
	public void PageRight() => _owner?.PageRight();

	// WPF scrolls three lines per wheel notch.
	const int WheelLines = 3;

	/// <inheritdoc/>
	public void MouseWheelUp() { for (int i = 0; i < WheelLines; i++) LineUp(); }

	/// <inheritdoc/>
	public void MouseWheelDown() { for (int i = 0; i < WheelLines; i++) LineDown(); }

	/// <inheritdoc/>
	public void MouseWheelLeft() { for (int i = 0; i < WheelLines; i++) LineLeft(); }

	/// <inheritdoc/>
	public void MouseWheelRight() { for (int i = 0; i < WheelLines; i++) LineRight(); }

	/// <inheritdoc/>
	public void SetHorizontalOffset(double offset) => _owner?.ScrollToHorizontalOffset(offset);

	/// <inheritdoc/>
	public void SetVerticalOffset(double offset) => _owner?.ScrollToVerticalOffset(offset);

	/// <inheritdoc/>
	public Rect MakeVisible(Media.Visual visual, Rect rectangle) => rectangle;
}
